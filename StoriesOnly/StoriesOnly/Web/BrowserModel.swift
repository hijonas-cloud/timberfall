import Network
import SwiftUI
import WebKit

/// Owns the web view, and connects it to the rules and the screens.
@MainActor @Observable
final class BrowserModel: NSObject {
    static let home = URL(string: "https://www.instagram.com/")!

    struct BlockedPage: Identifiable {
        let id = UUID()
        let rule: String
        let time = Date()
    }

    // What the screens show.
    private(set) var hasLoadedOnce = false
    private(set) var isLoading = false
    private(set) var progress = 0.0
    private(set) var isOffline = false
    private(set) var path = "/"
    private(set) var toast: String?
    private(set) var ruleStatuses: [RuleStatus] = []
    private(set) var isSafePage = false
    private(set) var engineError: String?
    private(set) var blockedPages: [BlockedPage] = []
    private(set) var isBlockingPaused = false

    @ObservationIgnored let webView: WKWebView
    @ObservationIgnored private let settings: SettingsStore
    @ObservationIgnored private let engine: RuleEngine
    @ObservationIgnored private var allowedReel: String?
    @ObservationIgnored private var redirectGuard = RedirectGuard()
    @ObservationIgnored private var pageStopGuard = RedirectGuard()
    @ObservationIgnored private var observations: [NSKeyValueObservation] = []
    @ObservationIgnored private var toastTask: Task<Void, Never>?
    @ObservationIgnored private let network = NWPathMonitor()
    @ObservationIgnored private let refresh = UIRefreshControl()

    init(settings: SettingsStore, engine: RuleEngine? = nil) {
        self.settings = settings
        self.engine = engine ?? RuleEngine()

        let configuration = WKWebViewConfiguration()
        configuration.websiteDataStore = .default()          // keeps you logged in
        configuration.allowsInlineMediaPlayback = true       // stories play inside the page
        configuration.mediaTypesRequiringUserActionForPlayback = []
        // Without this, Instagram doesn't recognise the browser as mobile Safari.
        let version = UIDevice.current.systemVersion.split(separator: ".").prefix(2).joined(separator: ".")
        configuration.applicationNameForUserAgent = "Version/\(version) Mobile/15E148 Safari/604.1"
        webView = WKWebView(frame: .zero, configuration: configuration)
        super.init()
        #if DEBUG
        webView.isInspectable = true                         // for fixing rules, see the README
        #endif

        engineError = self.engine.loadError
        configuration.userContentController.add(self, contentWorld: RuleEngine.world, name: RuleEngine.messageName)
        webView.navigationDelegate = self
        webView.uiDelegate = self
        webView.allowsBackForwardNavigationGestures = true
        webView.isOpaque = false                             // no white flash in dark mode
        webView.backgroundColor = .systemBackground
        webView.underPageBackgroundColor = .systemBackground
        refresh.addAction(UIAction { [weak self] _ in self?.reload() }, for: .valueChanged)
        webView.scrollView.refreshControl = refresh

        observe()
        installScripts()
        settings.onChange = { [weak self] in self?.applySettings() }
    }

    // MARK: Actions

    func start() {
        guard webView.url == nil, !webView.isLoading else { return }
        goHome()
    }

    func goHome() { open("/") }

    func reload() {
        isOffline = false
        if webView.url == nil { goHome() } else { webView.reload() }
    }

    func stopMedia(_ stopped: Bool) {
        webView.setAllMediaPlaybackSuspended(stopped)
    }

    /// Logs out by removing everything Instagram stored in this app.
    func clearWebsiteData() async {
        let types = WKWebsiteDataStore.allWebsiteDataTypes()
        await webView.configuration.websiteDataStore.removeData(ofTypes: types, modifiedSince: .distantPast)
        goHome()
    }

    private func open(_ path: String) {
        guard let url = URL(string: path, relativeTo: Self.home)?.absoluteURL else { return }
        webView.load(URLRequest(url: url))
    }

    // MARK: Rules

    private var config: RuleConfig {
        RuleConfig(hidden: settings.hidden, allowMessageReel: settings.allowMessageReel,
                   allowedReel: allowedReel, paused: isBlockingPaused)
    }

    /// Scripts for pages that are loaded from now on.
    private func installScripts() {
        let controller = webView.configuration.userContentController
        controller.removeAllUserScripts()
        engine.userScripts(config: config).forEach(controller.addUserScript)
    }

    /// Applies changed switches to the page that is open now.
    private func applySettings() {
        isBlockingPaused = false
        redirectGuard = RedirectGuard()
        updatePage()
    }

    private func updatePage() {
        installScripts()
        run("globalThis.StoriesOnlyEngine?.update?.(\(config.json));")
    }

    private func run(_ script: String) {
        webView.evaluateJavaScript(script + " null", in: nil, in: RuleEngine.world) { _ in }
    }

    private func pageWasBlocked(rule: String, redirect: String?) {
        blockedPages.insert(BlockedPage(rule: rule), at: 0)
        blockedPages = Array(blockedPages.prefix(20))
        guard let redirect else {
            show("Hidden by your settings")
            return
        }
        if redirectGuard.shouldPause() {
            isBlockingPaused = true
            updatePage()
            show("Instagram keeps opening a hidden page, so page blocking is paused")
        } else {
            show("Hidden by your settings")
            open(redirect)
        }
    }

    private func show(_ message: String) {
        toast = message
        toastTask?.cancel()
        toastTask = Task { [weak self] in
            try? await Task.sleep(for: .seconds(2.5))
            if !Task.isCancelled { self?.toast = nil }
        }
    }

    // MARK: Watching the web view

    private func observe() {
        observations = [
            // This also changes when Instagram switches page without a reload.
            webView.observe(\.url) { [weak self] _, _ in
                MainActor.assumeIsolated { self?.addressChanged() }
            },
            webView.observe(\.estimatedProgress) { [weak self] view, _ in
                MainActor.assumeIsolated { self?.progress = view.estimatedProgress }
            },
            webView.observe(\.isLoading) { [weak self] view, _ in
                MainActor.assumeIsolated { self?.isLoading = view.isLoading }
            }
        ]
        network.pathUpdateHandler = { path in
            let isOnline = path.status == .satisfied
            Task { @MainActor [weak self] in
                // Try again by itself when the connection returns.
                if isOnline, self?.isOffline == true { self?.reload() }
            }
        }
        network.start(queue: .main)
    }

    private func addressChanged() {
        path = webView.url?.path() ?? "/"
        run("globalThis.StoriesOnlyEngine?.check?.();")
        // Pulling down must not reload in the middle of a story, reel or chat.
        let noRefresh = ["/stories/", "/reel", "/direct/"].contains { path.hasPrefix($0) }
        webView.scrollView.refreshControl = noRefresh ? nil : refresh
    }

    private func finishedLoading() {
        refresh.endRefreshing()
    }

    private func failed(_ error: Error) {
        finishedLoading()
        let error = error as NSError
        // Not real failures: a load we stopped or replaced ourselves.
        if error.domain == NSURLErrorDomain, error.code == NSURLErrorCancelled { return }
        if error.domain == "WebKitErrorDomain", error.code == 102 { return }
        isOffline = true
    }
}

// MARK: - Messages from Engine.js

extension BrowserModel: WKScriptMessageHandler {
    func userContentController(_ controller: WKUserContentController, didReceive message: WKScriptMessage) {
        guard let body = message.body as? [String: Any], let type = body["type"] as? String else { return }
        switch type {
        case "report":
            ruleStatuses = (body["rules"] as? [[String: Any]] ?? []).compactMap(RuleStatus.init)
            isSafePage = body["safePage"] as? Bool ?? false
        case "blocked":
            let redirects = body["redirect"] as? Bool ?? true
            pageWasBlocked(rule: body["rule"] as? String ?? "?",
                           redirect: redirects ? body["to"] as? String ?? "/" : nil)
        case "allowReel":
            let id = body["id"] as? String ?? ""
            allowedReel = id.isEmpty ? nil : id
            installScripts()
        case "error":
            engineError = body["message"] as? String
        default:
            break
        }
    }
}

// MARK: - Navigation

extension BrowserModel: WKNavigationDelegate {
    func webView(_ webView: WKWebView, decidePolicyFor action: WKNavigationAction) async -> WKNavigationActionPolicy {
        guard let url = action.request.url else { return .cancel }
        // Frames inside a page (such as captchas) are part of that page.
        if let frame = action.targetFrame, !frame.isMainFrame { return .allow }
        return allows(url, isTap: action.navigationType == .linkActivated, isNewWindow: action.targetFrame == nil)
            ? .allow : .cancel
    }

    private func allows(_ url: URL, isTap: Bool, isNewWindow: Bool) -> Bool {
        let decision = LinkPolicy.decide(url: url, isTap: isTap, current: webView.url,
                                         hideAppLinks: settings.hidden.contains(.appBanners))
        switch decision {
        case .ignore:
            return false
        case .openOutside(let target):
            UIApplication.shared.open(target)
            return false
        case .openInstead(let target):
            webView.load(URLRequest(url: target))
            return false
        case .openHere:
            break
        }

        let verdict = engine.judge(from: webView.url, to: url, config: config)
        if verdict.isBlocked {
            // A tapped link just doesn't open. Anything else would leave an empty page.
            let stay = webView.url != nil && (isTap || isNewWindow)
            pageWasBlocked(rule: verdict.rule, redirect: stay ? nil : verdict.redirect)
            return false
        }
        if verdict.allowedReel != allowedReel {
            allowedReel = verdict.allowedReel
            installScripts()
        }
        if isNewWindow {                    // there are no tabs: open it right here
            if url.scheme != "about" { webView.load(URLRequest(url: url)) }
            return false
        }
        return true
    }

    func webView(_ webView: WKWebView, didCommit navigation: WKNavigation!) {
        isOffline = false
        engineError = engine.loadError
        // Show the page even if one slow picture or script keeps it "loading".
        Task { [weak self] in
            try? await Task.sleep(for: .seconds(4))
            self?.hasLoadedOnce = true
        }
    }

    func webView(_ webView: WKWebView, didFinish navigation: WKNavigation!) {
        hasLoadedOnce = true
        finishedLoading()
    }

    func webView(_ webView: WKWebView, didFail navigation: WKNavigation!, withError error: Error) {
        finishedLoading()   // the page is partly there, so keep showing it
        hasLoadedOnce = true
    }

    func webView(_ webView: WKWebView, didFailProvisionalNavigation navigation: WKNavigation!, withError error: Error) {
        failed(error)
    }

    func webViewWebContentProcessDidTerminate(_ webView: WKWebView) {
        // Usually iOS just freed the page's memory while the app was in the background.
        // If it keeps happening, stop and show "Try again" instead of reloading forever.
        if pageStopGuard.shouldPause() { isOffline = true } else { reload() }
    }
}

// MARK: - Pop-ups, camera and microphone

extension BrowserModel: WKUIDelegate {
    func webView(_ webView: WKWebView, createWebViewWith configuration: WKWebViewConfiguration,
                 for action: WKNavigationAction, windowFeatures: WKWindowFeatures) -> WKWebView? {
        nil                 // new windows are handled in decidePolicyFor
    }

    func webView(_ webView: WKWebView, decideMediaCapturePermissionsFor origin: WKSecurityOrigin,
                 initiatedBy frame: WKFrameInfo, type: WKMediaCaptureType) async -> WKPermissionDecision {
        LinkPolicy.belongs(origin.host, to: "instagram.com") ? .prompt : .deny
    }

    func webView(_ webView: WKWebView, runJavaScriptAlertPanelWithMessage message: String,
                 initiatedByFrame frame: WKFrameInfo) async {
        _ = await ask(message, canCancel: false)
    }

    func webView(_ webView: WKWebView, runJavaScriptConfirmPanelWithMessage message: String,
                 initiatedByFrame frame: WKFrameInfo) async -> Bool {
        await ask(message, canCancel: true)
    }

    private func ask(_ message: String, canCancel: Bool) async -> Bool {
        var presenter = webView.window?.rootViewController
        while let next = presenter?.presentedViewController { presenter = next }
        guard let presenter, !presenter.isBeingDismissed else { return false }
        return await withCheckedContinuation { continuation in
            let alert = UIAlertController(title: nil, message: message, preferredStyle: .alert)
            if canCancel {
                alert.addAction(UIAlertAction(title: "Cancel", style: .cancel) { _ in continuation.resume(returning: false) })
            }
            alert.addAction(UIAlertAction(title: "OK", style: .default) { _ in continuation.resume(returning: true) })
            presenter.present(alert, animated: true)
        }
    }
}
