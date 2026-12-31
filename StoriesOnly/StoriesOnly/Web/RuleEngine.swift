import JavaScriptCore
import WebKit

/// What the rules need to know. Sent to Engine.js as JSON.
struct RuleConfig: Codable, Equatable {
    var settings: [String: Bool]
    var allowMessageReel: Bool
    var allowedReel: String?
    var paused = false

    init(hidden: Set<HideOption>, allowMessageReel: Bool, allowedReel: String? = nil, paused: Bool = false) {
        settings = Dictionary(uniqueKeysWithValues: HideOption.allCases.map { ($0.rawValue, hidden.contains($0)) })
        self.allowMessageReel = allowMessageReel
        self.allowedReel = allowedReel
        self.paused = paused
    }

    var json: String {
        let data = (try? JSONEncoder().encode(self)) ?? Data("{\"settings\":{}}".utf8)
        return String(decoding: data, as: UTF8.self)
    }
}

/// Loads HidingRules.js and Engine.js. The same files run inside the page, to
/// hide things, and here in the app, to judge an address before it is loaded.
@MainActor
final class RuleEngine {
    struct Verdict: Equatable {
        var isBlocked = false
        var rule = ""
        var redirect = "/"
        var allowedReel: String?
    }

    /// A separate JavaScript world, so Instagram's own scripts can't see ours.
    static let world = WKContentWorld.world(name: "StoriesOnly")
    static let messageName = "storiesOnly"

    /// Set when the rules file can't be used, for example because of a typing mistake.
    private(set) var loadError: String?
    private let source: String
    private let context = JSContext()

    init(rules: String? = nil) {
        let rules = rules ?? Self.file("HidingRules")
        let engine = Self.file("Engine")
        // Kept as two scripts: a mistake in the rules must not stop the engine.
        source = engine
        rulesSource = rules
        context?.exceptionHandler = { [weak self] _, error in
            let line = error?.objectForKeyedSubscript("line")?.toInt32() ?? 0
            let text = "HidingRules.js, line \(line): \(error?.toString() ?? "unknown error")"
            MainActor.assumeIsolated { if self?.loadError == nil { self?.loadError = text } }
        }
        context?.evaluateScript(rules)
        context?.evaluateScript(engine)
        if rules.isEmpty || engine.isEmpty { loadError = "The rules files are missing from the app." }
    }

    private let rulesSource: String

    private static func file(_ name: String) -> String {
        guard let url = Bundle.main.url(forResource: name, withExtension: "js") else { return "" }
        return (try? String(contentsOf: url, encoding: .utf8)) ?? ""
    }

    func userScripts(config: RuleConfig) -> [WKUserScript] {
        ["globalThis.StoriesOnlyConfig = \(config.json);", rulesSource, source].map {
            WKUserScript(source: $0, injectionTime: .atDocumentStart, forMainFrameOnly: true, in: Self.world)
        }
    }

    func judge(from: URL?, to: URL, config: RuleConfig) -> Verdict {
        guard let context,
              let decide = context.objectForKeyedSubscript("StoriesOnlyEngine")?.objectForKeyedSubscript("decide"),
              let settings = context.evaluateScript("(\(config.json))"),
              let result = decide.call(withArguments: [
                from?.absoluteString ?? "", to.absoluteString, settings, config.allowedReel ?? NSNull()
              ]), result.isObject
        else { return Verdict(allowedReel: config.allowedReel) }   // if in doubt, let the page load

        let reel = result.objectForKeyedSubscript("allowedReel")
        let rule = result.objectForKeyedSubscript("rule")
        return Verdict(
            isBlocked: result.objectForKeyedSubscript("block")?.toBool() ?? false,
            rule: rule?.isString == true ? rule?.toString() ?? "" : "",
            redirect: result.objectForKeyedSubscript("to")?.toString() ?? "/",
            allowedReel: reel?.isString == true ? reel?.toString() : nil
        )
    }
}

/// One line in the Debug screen.
struct RuleStatus: Identifiable, Equatable {
    let id: String
    let setting: String
    let now: Int
    let most: Int
    let error: String

    init?(_ value: [String: Any]) {
        guard let id = value["id"] as? String, let setting = value["setting"] as? String else { return nil }
        self.id = id
        self.setting = setting
        now = value["now"] as? Int ?? 0
        most = value["most"] as? Int ?? 0
        error = value["error"] as? String ?? ""
    }
}

/// Stops an endless loop, in case Instagram itself keeps sending us back to a blocked page.
struct RedirectGuard {
    private var times: [Date] = []

    mutating func shouldPause(at now: Date = Date()) -> Bool {
        times = times.filter { now.timeIntervalSince($0) < 15 } + [now]
        return times.count > 4
    }
}
