import SwiftUI

@main
struct StoriesOnlyApp: App {
    @State private var settings: SettingsStore
    @State private var browser: BrowserModel
    @State private var timeLimit = TimeLimit()

    init() {
        let settings = SettingsStore()
        _settings = State(initialValue: settings)
        _browser = State(initialValue: BrowserModel(settings: settings))
    }

    var body: some Scene {
        WindowGroup {
            RootView()
                .environment(settings)
                .environment(browser)
                .environment(timeLimit)
                .preferredColorScheme(settings.appearance.colorScheme)
        }
    }
}
