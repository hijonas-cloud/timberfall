import SwiftUI

enum Appearance: String, CaseIterable, Identifiable {
    case system, light, dark

    var id: String { rawValue }
    var title: String { rawValue.capitalized }
    var colorScheme: ColorScheme? {
        switch self {
        case .system: nil
        case .light: .light
        case .dark: .dark
        }
    }
}

/// The user's choices. Every change is saved at once, on this iPhone only.
@MainActor @Observable
final class SettingsStore {
    private(set) var preset: Preset
    private(set) var customHidden: Set<HideOption>
    var allowMessageReel: Bool {
        didSet { defaults.set(allowMessageReel, forKey: Key.allowMessageReel); onChange?() }
    }
    var appearance: Appearance {
        didSet { defaults.set(appearance.rawValue, forKey: Key.appearance) }
    }

    /// Called when the hiding rules must be applied again.
    @ObservationIgnored var onChange: (() -> Void)?
    @ObservationIgnored private let defaults: UserDefaults

    private enum Key {
        static let preset = "preset"
        static let customHidden = "customHidden"
        static let allowMessageReel = "allowMessageReel"
        static let appearance = "appearance"
    }

    init(defaults: UserDefaults = .standard) {
        self.defaults = defaults
        preset = defaults.string(forKey: Key.preset).flatMap(Preset.init) ?? .storiesOnly
        let saved = defaults.stringArray(forKey: Key.customHidden)?.compactMap(HideOption.init)
        customHidden = saved.map(Set.init) ?? Preset.storiesOnly.hidden ?? []
        allowMessageReel = defaults.object(forKey: Key.allowMessageReel) as? Bool ?? true
        appearance = defaults.string(forKey: Key.appearance).flatMap(Appearance.init) ?? .system
    }

    var hidden: Set<HideOption> { preset.hidden ?? customHidden }

    func select(_ preset: Preset) {
        self.preset = preset
        save()
    }

    /// Changing a switch while a preset is active turns it into your Custom setup.
    func setHidden(_ option: HideOption, _ isHidden: Bool) {
        var switches = hidden
        if isHidden { switches.insert(option) } else { switches.remove(option) }
        customHidden = switches
        preset = .custom
        save()
    }

    private func save() {
        defaults.set(preset.rawValue, forKey: Key.preset)
        defaults.set(customHidden.map(\.rawValue).sorted(), forKey: Key.customHidden)
        onChange?()
    }
}
