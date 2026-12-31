import WebKit
import XCTest
@testable import StoriesOnly

/// Runs the real rules in a real iPhone web view, on made-up pages that copy
/// the structure of Instagram's (see the Fixtures folder). No internet needed.
@MainActor
final class RulesOnPageTests: XCTestCase, WKScriptMessageHandler {
    private var webView: WKWebView!
    private var messages: [[String: Any]] = []

    nonisolated func userContentController(_ c: WKUserContentController, didReceive message: WKScriptMessage) {
        MainActor.assumeIsolated { messages.append(message.body as? [String: Any] ?? [:]) }
    }

    private func open(_ fixture: String, path: String = "/", hiding hidden: Set<HideOption>,
                      rules: String? = nil) async throws {
        messages = []
        let engine = RuleEngine(rules: rules)
        let configuration = WKWebViewConfiguration()
        configuration.websiteDataStore = .nonPersistent()
        let controller = configuration.userContentController
        controller.add(self, contentWorld: RuleEngine.world, name: RuleEngine.messageName)
        engine.userScripts(config: RuleConfig(hidden: hidden, allowMessageReel: true)).forEach(controller.addUserScript)
        webView = WKWebView(frame: CGRect(x: 0, y: 0, width: 390, height: 800), configuration: configuration)
        showOnScreen()
        let file = try XCTUnwrap(Bundle(for: Self.self).url(forResource: fixture, withExtension: "html"))
        let html = try String(contentsOf: file, encoding: .utf8)
        webView.loadHTMLString(html, baseURL: URL(string: "https://www.instagram.com" + path))
        try await wait { !self.webView.isLoading && !self.messages.isEmpty }
        try await Task.sleep(for: .milliseconds(400))
    }

    /// iOS puts web pages that aren't on screen to sleep.
    private func showOnScreen() {
        let scene = UIApplication.shared.connectedScenes.compactMap { $0 as? UIWindowScene }.first
        scene?.windows.first?.addSubview(webView)
    }

    override func tearDown() async throws {
        webView?.removeFromSuperview()
        webView = nil
    }

    private func wait(until condition: () -> Bool) async throws {
        for _ in 0..<600 where !condition() { try await Task.sleep(for: .milliseconds(100)) }
        XCTAssertTrue(condition(), "Timed out")
    }

    private func apply(_ hidden: Set<HideOption>) async throws {
        let json = RuleConfig(hidden: hidden, allowMessageReel: true).json
        _ = try await webView.evaluateJavaScript("StoriesOnlyEngine.update(\(json)); 1", in: nil, contentWorld: RuleEngine.world)
    }

    /// Ids of the hidden elements, judged from the page's own world. Things inside
    /// a hidden box are left out: they can't be seen, whatever their own style says.
    private func hiddenIDs() async throws -> Set<String> {
        let script = """
            (() => { const gone = e => getComputedStyle(e).display === 'none';
              const inside = e => { for (let p = e.parentElement; p; p = p.parentElement) if (gone(p)) return true; return false; };
              return [...document.querySelectorAll('body [id]')].filter(e => gone(e) && !inside(e)).map(e => e.id); })()
            """
        return Set(try await webView.evaluateJavaScript(script) as? [String] ?? [])
    }

    /// Waits briefly, because WebKit may draw a change a moment after it was made.
    private func expectHidden(_ ids: Set<String>, _ note: String = "", line: UInt = #line) async throws {
        var hidden = try await hiddenIDs()
        var tries = 0
        while hidden != ids, tries < 30 {
            try await Task.sleep(for: .milliseconds(100))
            hidden = try await hiddenIDs()
            tries += 1
        }
        if tries > 0 { print("DOM|SETTLED after \(tries) x 0.1 s: \(note)") }
        XCTAssertEqual(hidden, ids, note, line: line)
    }

    private var blocked: [[String: Any]] { messages.filter { $0["type"] as? String == "blocked" } }

    func testEverySwitchHidesOnlyItsOwnThings() async throws {
        try await open("home", hiding: [])
        try await expectHidden([])
        let expected: [(HideOption, Set<String>)] = [
            (.reelsTab, ["reelswrap"]),
            (.feedReels, ["reel", "reelrow"]),
            (.homeFeed, ["feed", "sentinel"]),
            (.suggested, ["suggested", "people"]),
            (.sponsored, ["ad"]),
            (.likeCounts, ["likes", "likedby", "esp", "flikes"]),
            (.comments, ["cbtn", "ccount", "allc", "cform", "fcbtn"]),
            (.notifications, ["notifwrap"]),
            (.messages, ["dm"]),
            (.appBanners, ["banner", "getapp"])
        ]
        for (option, ids) in expected {
            try await apply([option])
            try await expectHidden(ids, "\(option)")
        }
        try await apply([])
        try await expectHidden([], "everything must come back")
    }

    func testStoriesOnlyPresetKeepsStoriesSearchAndMessages() async throws {
        try await open("home", hiding: Preset.storiesOnly.hidden!)
        let hidden = try await hiddenIDs()
        XCTAssertTrue(hidden.isSuperset(of: ["feed", "sentinel", "reelswrap", "notifwrap", "banner"]))
        XCTAssertTrue(hidden.isDisjoint(with: ["traywrap", "tabs", "dm", "top"]))
    }

    func testPostsLoadedLaterAreHiddenToo() async throws {
        try await open("home", hiding: [.sponsored])
        _ = try await webView.evaluateJavaScript("""
            const a = document.createElement('article'); a.id = 'late';
            a.innerHTML = '<header><span>Sponsored</span></header>'; document.querySelector('#feed').append(a); 1
            """)
        try await Task.sleep(for: .milliseconds(600))
        try await expectHidden(["ad", "late"])
    }

    func testPageChangeWithoutReloadIsNoticed() async throws {
        try await open("home", hiding: [.reelsTab])
        _ = try await webView.evaluateJavaScript("history.pushState({}, '', '/reels/ZZZ/'); 1")
        try await wait { !self.blocked.isEmpty }
        XCTAssertEqual(blocked.first?["to"] as? String, "/")
    }

    func testReelFromMessagePlaysAloneButNextOneIsBlocked() async throws {
        try await open("post", path: "/direct/t/1/", hiding: [.reelsTab])
        _ = try await webView.evaluateJavaScript("history.pushState({}, '', '/reel/AAA/'); 1")
        try await wait { self.messages.contains { $0["id"] as? String == "AAA" } }
        XCTAssertTrue(blocked.isEmpty)
        let swipeStopped = try await webView.evaluateJavaScript(
            "!document.body.dispatchEvent(new WheelEvent('wheel', { bubbles: true, cancelable: true, deltaY: 50 }))") as? Bool
        XCTAssertEqual(swipeStopped, true)
        _ = try await webView.evaluateJavaScript("history.pushState({}, '', '/reels/BBB/'); 1")
        try await wait { !self.blocked.isEmpty }
        XCTAssertEqual(blocked.first?["to"] as? String, "/direct/inbox/")
    }

    func testExploreHidesGridButKeepsSearchResults() async throws {
        try await open("explore", path: "/explore/", hiding: [.explore])
        try await expectHidden(["grid", "spinner"])
        _ = try await webView.evaluateJavaScript("document.querySelector('#grid').innerHTML = '<a href=\"/somebody/\">x</a>'; 1")
        try await Task.sleep(for: .milliseconds(600))
        let whileSearching = try await hiddenIDs()
        XCTAssertFalse(whileSearching.contains("grid"))
    }

    func testCommentsOnPostAreHiddenButCaptionStays() async throws {
        try await open("post", path: "/p/A/", hiding: [.comments])
        try await expectHidden(["cbtn", "c1", "c2", "cform"])
    }

    func testLoginPageIsNeverTouched() async throws {
        try await open("login", hiding: Set(HideOption.allCases))
        try await expectHidden([])
    }

    func testBrokenRuleDoesNotStopTheOthers() async throws {
        let url = try XCTUnwrap(Bundle.main.url(forResource: "HidingRules", withExtension: "js"))
        let broken = """
            ;StoriesOnlyRules.rules.unshift({ id: "broken", setting: "sponsored", css: ["a[[["],
              find: function () { throw new Error("boom"); } });
            """
        try await open("home", hiding: [.sponsored], rules: String(contentsOf: url, encoding: .utf8) + broken)
        try await expectHidden(["ad"])
        let rules = messages.last { $0["type"] as? String == "report" }?["rules"] as? [[String: Any]]
        XCTAssertEqual(rules?.first?["error"] as? String, "boom")
    }

    func testUnreadableRulesFileLeavesPageWorking() async throws {
        XCTAssertNotNil(RuleEngine(rules: "globalThis.StoriesOnlyRules = {{{").loadError)
        try await open("home", hiding: Set(HideOption.allCases), rules: "globalThis.StoriesOnlyRules = {{{")
        try await expectHidden([])
    }

    func testStartScreenWithoutPasswordBoxIsNeverTouched() async throws {
        try await open("landing", hiding: Set(HideOption.allCases))
        try await expectHidden([])
    }

    /// The real instagram.com, logged out. Needs internet, and is skipped without it.
    func testRealLoggedOutPageStaysUsable() async throws {
        let configuration = WKWebViewConfiguration()
        configuration.websiteDataStore = .nonPersistent()
        configuration.applicationNameForUserAgent = "Version/18.0 Mobile/15E148 Safari/604.1"
        let controller = configuration.userContentController
        controller.add(self, contentWorld: RuleEngine.world, name: RuleEngine.messageName)
        let config = RuleConfig(hidden: Set(HideOption.allCases), allowMessageReel: true)
        RuleEngine().userScripts(config: config).forEach(controller.addUserScript)
        webView = WKWebView(frame: CGRect(x: 0, y: 0, width: 390, height: 800), configuration: configuration)
        showOnScreen()
        webView.load(URLRequest(url: BrowserModel.home))
        for _ in 0..<40 where webView.isLoading || webView.url == nil { try await Task.sleep(for: .milliseconds(500)) }
        for _ in 0..<90 {
            let size = try await webView.evaluateJavaScript("document.querySelectorAll('main a, main button, main input, main [role=button]').length") as? Int ?? 0
            if size > 1 { break }
            try await Task.sleep(for: .seconds(1))
        }
        try await Task.sleep(for: .seconds(5))
        let outline = try await webView.evaluateJavaScript("""
            (() => { const out = []; const walk = (e, d) => {
              if (/^(SCRIPT|STYLE|LINK|SVG|PATH|NOSCRIPT|OPTION)$/i.test(e.tagName) || out.length > 300) return;
              const own = [...e.childNodes].filter(n => n.nodeType === 3).map(n => n.data.trim()).join(' ').slice(0, 40);
              const about = ['id', 'role', 'href', 'type', 'name', 'action', 'aria-label'].map(a => e.getAttribute(a) ? a + '=' + e.getAttribute(a).slice(0, 50) : '').filter(Boolean).join(' ');
              const gone = getComputedStyle(e).display === 'none' ? ' HIDDEN' : '';
              if (own || about || gone || /^(MAIN|ARTICLE|FORM|HEADER|NAV|SECTION|BUTTON|INPUT)$/.test(e.tagName))
                out.push(d + ' ' + e.tagName + ' ' + about + ' "' + own + '"' + gone);
              [...e.children].forEach(c => walk(c, d + 1)); }; walk(document.body, 0);
              return location.pathname + '\\n' + out.join('\\n'); })()
            """) as? String ?? ""
        for line in outline.split(separator: "\n") { print("DOM|\(line)") }
        try XCTSkipIf(outline.count < 200, "Instagram could not be loaded")
        let report = messages.last { $0["type"] as? String == "report" }
        XCTAssertEqual(report?["safePage"] as? Bool, true, "The login screen must be recognised")
        let visibleButtons = try await webView.evaluateJavaScript(
            "[...document.querySelectorAll('main button, main input')].filter(e => e.getClientRects().length).length") as? Int ?? 0
        XCTAssertGreaterThanOrEqual(visibleButtons, 2, "Buttons on the login screen must be visible")
    }

    /// Presses Log in on the real start page, using the app's own browser code.
    func testRealLogInButtonOpensForm() async throws {
        let browser = BrowserModel(settings: SettingsStore(defaults: UserDefaults(suiteName: "login-test")!))
        webView = browser.webView
        webView.frame = CGRect(x: 0, y: 0, width: 390, height: 800)
        showOnScreen()
        browser.start()
        let find = "[...document.querySelectorAll('main button')].find(b => b.textContent.trim() === 'Log in')"
        var found = false
        for _ in 0..<90 where !found {
            try await Task.sleep(for: .seconds(1))
            found = (try? await webView.evaluateJavaScript("!!" + find)) as? Bool ?? false
        }
        try XCTSkipIf(!found, "Instagram could not be loaded, or shows another start page")
        print("DOM|pressing Log in")
        _ = try? await webView.evaluateJavaScript("(\(find)).click(); 1")
        var hasPasswordBox = false
        for second in 0..<60 where !hasPasswordBox {
            try await Task.sleep(for: .seconds(1))
            hasPasswordBox = (try? await webView.evaluateJavaScript("!!document.querySelector('input[type=password]')")) as? Bool ?? false
            if second % 10 == 0 { print("DOM|page: \(webView.url?.path() ?? "-") password box: \(hasPasswordBox)") }
        }
        XCTAssertTrue(hasPasswordBox, "No password box at \(webView.url?.path() ?? "-")")
    }
}
