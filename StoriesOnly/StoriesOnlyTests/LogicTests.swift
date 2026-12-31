import XCTest
@testable import StoriesOnly

@MainActor
final class LogicTests: XCTestCase {
    private func url(_ text: String) -> URL { URL(string: text.hasPrefix("/") ? "https://www.instagram.com" + text : text)! }

    private func freshDefaults() -> UserDefaults {
        let name = "test-" + UUID().uuidString
        addTeardownBlock { UserDefaults().removePersistentDomain(forName: name) }
        return UserDefaults(suiteName: name)!
    }

    // MARK: Blocked addresses

    func testBlockedAddresses() {
        let engine = RuleEngine()
        XCTAssertNil(engine.loadError)
        let config = RuleConfig(hidden: Set(HideOption.allCases), allowMessageReel: true)
        func rule(_ path: String, from: String = "/") -> String {
            engine.judge(from: url(from), to: url(path), config: config).rule
        }
        XCTAssertEqual(rule("/reels/"), "url-reels")
        XCTAssertEqual(rule("/reel/A/?igsh=1"), "url-reels")
        XCTAssertEqual(rule("/bob/reels"), "url-profile-reels")
        XCTAssertEqual(rule("/bob/reel/A/"), "url-profile-reels")
        XCTAssertEqual(rule("/explore/people/"), "url-suggested-people")
        XCTAssertEqual(rule("/direct/inbox/"), "url-messages")
        XCTAssertEqual(rule("/u/direct/"), "url-messages")
        XCTAssertEqual(rule("/accounts/activity/"), "url-notifications")
        XCTAssertEqual(rule("/reel/A/", from: "/direct/t/1/"), "")
        for fine in ["/", "/explore/", "/explore/search/keyword/?q=reels", "/stories/bob/12/", "/reelsfan/", "/p/A/",
                     "/accounts/login/", "/challenge/x/", "https://example.com/reels/"] {
            XCTAssertEqual(rule(fine), "", fine)
        }
    }

    func testMessageReelSwitch() {
        let engine = RuleEngine()
        var config = RuleConfig(hidden: [.reelsTab], allowMessageReel: true)
        let opened = engine.judge(from: url("/direct/t/1/"), to: url("/reel/A/"), config: config)
        XCTAssertEqual(opened.allowedReel, "A")
        config.allowedReel = "A"
        XCTAssertFalse(engine.judge(from: url("/reel/A/"), to: url("/reel/A/"), config: config).isBlocked)
        XCTAssertTrue(engine.judge(from: url("/reel/A/"), to: url("/reel/B/"), config: config).isBlocked)
        config = RuleConfig(hidden: [.reelsTab], allowMessageReel: false)
        XCTAssertTrue(engine.judge(from: url("/direct/t/1/"), to: url("/reel/A/"), config: config).isBlocked)
    }

    func testRedirectGuardStopsLoops() {
        var redirects = RedirectGuard()
        let start = Date()
        XCTAssertFalse((0..<4).map { redirects.shouldPause(at: start + Double($0)) }.contains(true))
        XCTAssertTrue(redirects.shouldPause(at: start + 4))
        XCTAssertFalse(redirects.shouldPause(at: start + 60))
    }

    // MARK: Links

    func testLinks() {
        func decide(_ text: String, tap: Bool = true, from: String = "/") -> LinkPolicy.Decision {
            LinkPolicy.decide(url: url(text), isTap: tap, current: url(from), hideAppLinks: true)
        }
        XCTAssertEqual(decide("/bob/"), .openHere)
        XCTAssertEqual(decide("https://example.com/a"), .openOutside(url("https://example.com/a")))
        XCTAssertEqual(decide("https://notinstagram.com/"), .openOutside(url("https://notinstagram.com/")))
        XCTAssertEqual(decide("https://l.instagram.com/?u=https%3A%2F%2Fexample.com%2Fa%3Fb%3D1&e=x"),
                       .openOutside(url("https://example.com/a?b=1")))
        XCTAssertEqual(decide("https://l.instagram.com/?u=https%3A%2F%2Fwww.instagram.com%2Fbob%2F"), .openInstead(url("/bob/")))
        XCTAssertEqual(decide("instagram://user?username=bob"), .ignore)
        XCTAssertEqual(decide("https://apps.apple.com/app/id389801252"), .ignore)
        // Login and security checks stay in the app.
        XCTAssertEqual(decide("https://www.facebook.com/dialog/oauth?x=1", tap: false), .openHere)
        XCTAssertEqual(decide("https://m.facebook.com/login.php", tap: false), .openHere)
        XCTAssertEqual(decide("https://check.example.com/", tap: false, from: "/challenge/1/"), .openHere)
        XCTAssertEqual(decide("https://help.example.com/", tap: true, from: "/accounts/login/"),
                       .openOutside(url("https://help.example.com/")))
        XCTAssertEqual(decide("https://www.facebook.com/somepage"), .openOutside(url("https://www.facebook.com/somepage")))
    }

    // MARK: Settings

    func testPresetsAndCustomAreSaved() {
        let defaults = freshDefaults()
        let store = SettingsStore(defaults: defaults)
        XCTAssertEqual(store.preset, .storiesOnly)
        var changes = 0
        store.onChange = { changes += 1 }
        store.select(.noReels)
        XCTAssertEqual(store.hidden, [.reelsTab, .feedReels])
        store.setHidden(.comments, true)
        XCTAssertEqual(store.preset, .custom)
        store.select(.everything)
        XCTAssertEqual(store.hidden, [])
        store.select(.custom)
        XCTAssertEqual(changes, 4)
        let reopened = SettingsStore(defaults: defaults)
        XCTAssertEqual(reopened.preset, .custom)
        XCTAssertEqual(reopened.hidden, [.reelsTab, .feedReels, .comments])
    }

    // MARK: Time limit

    func testTimeLimit() {
        var date = Date(timeIntervalSince1970: 1_800_000_000)
        let limit = TimeLimit(defaults: freshDefaults(), now: { date })
        limit.isEnabled = true
        limit.minutes = 5
        for _ in 0..<299 { limit.tick() }
        XCTAssertFalse(limit.isReached)
        limit.tick()
        XCTAssertTrue(limit.isReached)
        limit.addFiveMinutes()
        XCTAssertFalse(limit.isReached)
        for _ in 0..<300 { limit.tick() }
        XCTAssertTrue(limit.isReached)
        limit.turnOffForToday()
        XCTAssertFalse(limit.isReached)
        date += 86_400
        limit.tick()
        XCTAssertEqual(limit.usedSeconds, 1)
    }

    func testTimeLimitReminderGoesAwayTheNextDay() {
        var date = Date(timeIntervalSince1970: 1_800_000_000)
        let limit = TimeLimit(defaults: freshDefaults(), now: { date })
        limit.isEnabled = true
        limit.minutes = 5
        for _ in 0..<300 { limit.tick() }
        XCTAssertTrue(limit.isReached)
        date += 86_400
        limit.tick()
        XCTAssertFalse(limit.isReached)
    }
}
