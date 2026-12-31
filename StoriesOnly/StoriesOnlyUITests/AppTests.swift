import XCTest

/// Opens the real app and saves screenshots. Never logs in.
@MainActor
final class AppTests: XCTestCase {
    private let app = XCUIApplication()

    override func setUp() async throws { continueAfterFailure = true }

    private func screenshot(_ name: String) {
        let picture = XCTAttachment(screenshot: app.screenshot())
        picture.name = name
        picture.lifetime = .keepAlways
        add(picture)
    }

    func testOpensInstagramAndSettings() {
        app.launchArguments = ["-preset", "storiesOnly"]
        app.launch()
        let settings = app.buttons["settingsButton"]
        XCTAssertTrue(settings.waitForExistence(timeout: 60))
        _ = app.staticTexts["Opening Instagram…"].waitForNonExistence(timeout: 45)
        sleep(8)
        screenshot("1-first-page")
        // What the page shows without logging in, for the test log.
        let page = app.webViews.firstMatch.debugDescription
        let labels = page.components(separatedBy: "label: '").dropFirst().compactMap { $0.components(separatedBy: "'").first }
        print("PAGE-TEXTS:", labels.prefix(40).joined(separator: " | "))

        settings.tap()
        XCTAssertTrue(app.buttons["preset-storiesOnly"].waitForExistence(timeout: 40))
        screenshot("2-settings")
        app.buttons["preset-noReels"].tap()
        XCTAssertTrue(app.buttons["preset-noReels"].isSelected)

        let feed = app.switches["hide-homeFeed"]
        while !feed.isHittable { app.swipeUp(velocity: .slow) }
        XCTAssertEqual(feed.value as? String, "0")
        screenshot("3-switches")

        let debug = app.buttons["Debug: which rules matched"]
        for _ in 0..<6 where !(debug.exists && debug.isHittable) { app.swipeUp() }
        debug.tap()
        XCTAssertTrue(app.staticTexts["Page"].waitForExistence(timeout: 40))
        screenshot("4-debug")
    }

    /// The Log in button on Instagram's real start page must work inside the app.
    /// Stops at the empty form: nothing is typed.
    func testLoginFormOpens() {
        app.launchArguments = ["-preset", "storiesOnly"]
        app.launch()
        let login = app.webViews.buttons["Log in"].firstMatch
        XCTAssertTrue(login.waitForExistence(timeout: 120), "No Log in button")
        login.tap()
        XCTAssertTrue(app.webViews.secureTextFields.firstMatch.waitForExistence(timeout: 90), "No password box")
        print("PAGE-TEXTS: password box is shown")
        screenshot("6-login-form")
    }

    func testTimeLimitScreen() {
        // Launch arguments override saved settings for this launch only.
        app.launchArguments = ["-limitEnabled", "YES", "-limitMinutes", "<integer>0</integer>"]
        app.launch()
        let more = app.buttons["5 more minutes"]
        XCTAssertTrue(more.waitForExistence(timeout: 60))
        screenshot("5-time-limit")
    }
}
