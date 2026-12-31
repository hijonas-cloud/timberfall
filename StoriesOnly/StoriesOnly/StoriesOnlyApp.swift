import SwiftUI

@main
struct StoriesOnlyApp: App {
    @State private var settings = SettingsStore()
    @State private var timeLimit = TimeLimit()
    @State private var browser: BrowserModel?

    var body: some Scene {
        WindowGroup {
            Group {
                if let browser {
                    RootView().environment(browser)
                } else {
                    // The web view must not be created before the app's window is on
                    // screen. Otherwise iOS crashes at the first tap on the page
                    // ("Invalid parameter not satisfying: targetNode").
                    LoadingView().onAppear { browser = BrowserModel(settings: settings) }
                }
            }
            .environment(settings)
            .environment(timeLimit)
            .preferredColorScheme(settings.appearance.colorScheme)
        }
    }
}
