import SwiftUI

struct RootView: View {
    @Environment(BrowserModel.self) private var browser
    @Environment(TimeLimit.self) private var timeLimit
    @Environment(\.scenePhase) private var scenePhase
    @State private var showsSettings = false

    var body: some View {
        ZStack {
            background.ignoresSafeArea()
            WebView(webView: browser.webView)
                .ignoresSafeArea(.keyboard)      // the web view makes room for the keyboard itself
            if browser.isOffline {
                OfflineView { browser.reload() }
            } else if !browser.hasLoadedOnce {
                LoadingView()
            }
        }
        .overlay(alignment: .top) {
            if browser.isLoading, browser.hasLoadedOnce, !browser.isOffline {
                ProgressView(value: browser.progress)
                    .accessibilityLabel("Loading page")
            }
        }
        .overlay(alignment: .bottomTrailing) {
            if showsMenuButton { menuButton }
        }
        .overlay(alignment: .top) { toast }
        .overlay {
            if timeLimit.isReached {
                TimeLimitView()
                    .transition(.opacity)
            }
        }
        .animation(.default, value: browser.toast)
        .animation(.default, value: timeLimit.isReached)
        .sheet(isPresented: $showsSettings) { SettingsView() }
        .onAppear { browser.start() }
        .onChange(of: timeLimit.isReached) { _, reached in
            if reached { showsSettings = false }
            browser.stopMedia(reached)
        }
        .task(id: scenePhase) {
            guard scenePhase == .active else { return }
            if timeLimit.isReached { browser.stopMedia(true) }
            while !Task.isCancelled {
                try? await Task.sleep(for: .seconds(1))
                if !Task.isCancelled { timeLimit.tick() }
            }
        }
    }

    /// Stories are always dark, so the strips above and below should be too.
    private var background: Color {
        browser.path.hasPrefix("/stories/") ? .black : Color(.systemBackground)
    }

    /// Out of the way while watching a story or reel, or typing a message.
    private var showsMenuButton: Bool {
        browser.isOffline || !["/stories/", "/reel", "/direct/t/"].contains { browser.path.hasPrefix($0) }
    }

    private var menuButton: some View {
        Menu {
            Button("Settings", systemImage: "gearshape") { showsSettings = true }
            Button("Home", systemImage: "house") { browser.goHome() }
            Button("Reload", systemImage: "arrow.clockwise") { browser.reload() }
        } label: {
            Image(systemName: "slider.horizontal.3")
                .font(.body.weight(.semibold))
                .foregroundStyle(.primary)
                .frame(width: 44, height: 44)
                .background(.regularMaterial, in: .circle)
                .shadow(color: .black.opacity(0.15), radius: 6, y: 2)
        } primaryAction: {
            showsSettings = true
        }
        .accessibilityLabel("StoriesOnly settings")
        .accessibilityIdentifier("settingsButton")
        .padding(.trailing, 14)
        .padding(.bottom, 62)                   // above Instagram's own tab bar
    }

    @ViewBuilder private var toast: some View {
        if let message = browser.toast {
            Label(message, systemImage: "eye.slash")
                .font(.subheadline.weight(.medium))
                .padding(.horizontal, 16)
                .padding(.vertical, 10)
                .background(.regularMaterial, in: .rect(cornerRadius: 20))
                .padding(.horizontal, 24)
                .padding(.top, 10)
                .transition(.move(edge: .top).combined(with: .opacity))
        }
    }
}
