import Foundation

/// Counts the seconds the app is open today and says when the limit is reached.
@MainActor @Observable
final class TimeLimit {
    var isEnabled: Bool { didSet { defaults.set(isEnabled, forKey: "limitEnabled") } }
    var minutes: Int { didSet { defaults.set(minutes, forKey: "limitMinutes") } }
    private(set) var usedSeconds: Int
    private var extraSeconds: Int
    private var isOffToday: Bool
    private var day: String

    @ObservationIgnored private let defaults: UserDefaults
    @ObservationIgnored private let now: () -> Date

    init(defaults: UserDefaults = .standard, now: @escaping () -> Date = Date.init) {
        self.defaults = defaults
        self.now = now
        isEnabled = defaults.bool(forKey: "limitEnabled")
        minutes = defaults.object(forKey: "limitMinutes") as? Int ?? 20
        day = defaults.string(forKey: "limitDay") ?? ""
        usedSeconds = defaults.integer(forKey: "limitUsed")
        extraSeconds = defaults.integer(forKey: "limitExtra")
        isOffToday = defaults.bool(forKey: "limitOffToday")
        startNewDayIfNeeded()
    }

    var isReached: Bool { isEnabled && !isOffToday && usedSeconds >= minutes * 60 + extraSeconds }
    var usedMinutes: Int { usedSeconds / 60 }

    /// Called once a second while the app is on screen.
    func tick() {
        startNewDayIfNeeded()
        guard !isReached else { return }
        usedSeconds += 1
        save()
    }

    func addFiveMinutes() {
        extraSeconds = usedSeconds - minutes * 60 + 300
        save()
    }

    func turnOffForToday() {
        isOffToday = true
        save()
    }

    private func startNewDayIfNeeded() {
        let parts = Calendar.current.dateComponents([.year, .month, .day], from: now())
        let today = "\(parts.year ?? 0)-\(parts.month ?? 0)-\(parts.day ?? 0)"
        guard today != day else { return }
        day = today
        usedSeconds = 0
        extraSeconds = 0
        isOffToday = false
        save()
    }

    private func save() {
        defaults.set(day, forKey: "limitDay")
        defaults.set(usedSeconds, forKey: "limitUsed")
        defaults.set(extraSeconds, forKey: "limitExtra")
        defaults.set(isOffToday, forKey: "limitOffToday")
    }
}
