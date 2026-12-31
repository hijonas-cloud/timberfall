import SwiftUI

struct SettingsView: View {
    @Environment(SettingsStore.self) private var settings
    @Environment(BrowserModel.self) private var browser
    @Environment(TimeLimit.self) private var timeLimit
    @Environment(\.dismiss) private var dismiss
    @State private var confirmsLogout = false

    var body: some View {
        @Bindable var settings = settings
        @Bindable var timeLimit = timeLimit

        NavigationStack {
            Form {
                Section("Preset") {
                    ForEach(Preset.allCases) { preset in
                        presetRow(preset)
                    }
                }

                Section {
                    ForEach(HideOption.allCases) { option in
                        Toggle(isOn: Binding(
                            get: { settings.hidden.contains(option) },
                            set: { settings.setHidden(option, $0) }
                        )) {
                            Label {
                                Text(option.title)
                                if let note = option.note { Text(note) }
                            } icon: {
                                Image(systemName: option.symbol)
                            }
                        }
                        .accessibilityIdentifier("hide-\(option.rawValue)")
                    }
                } header: {
                    Text("Hide")
                } footer: {
                    Text("Changing a switch saves your choices as Custom.")
                }

                Section {
                    Toggle("Open Reels sent in messages", isOn: $settings.allowMessageReel)
                } footer: {
                    Text("Plays only the Reel you were sent. You can’t scroll on to the next one. Used when Reels pages are hidden.")
                }

                Section {
                    Toggle("Daily time limit", isOn: $timeLimit.isEnabled)
                    if timeLimit.isEnabled {
                        Stepper("\(timeLimit.minutes) minutes a day", value: $timeLimit.minutes, in: 5...180, step: 5)
                    }
                } footer: {
                    Text("Used today: \(timeLimit.usedMinutes) min")
                }

                Section {
                    Picker("Appearance", selection: $settings.appearance) {
                        ForEach(Appearance.allCases) { Text($0.title).tag($0) }
                    }
                }

                Section {
                    NavigationLink("Debug: which rules matched") { DebugView() }
                    Button("Log out and clear website data", role: .destructive) { confirmsLogout = true }
                } footer: {
                    Text("Your settings stay on this iPhone. StoriesOnly doesn’t collect anything, and it isn’t made by or connected to Instagram.")
                }
            }
            .navigationTitle("StoriesOnly")
            .navigationBarTitleDisplayMode(.inline)
            .toolbar {
                ToolbarItem(placement: .confirmationAction) {
                    Button("Done") { dismiss() }
                }
            }
            .alert("Log out of Instagram in this app?", isPresented: $confirmsLogout) {
                Button("Log out", role: .destructive) {
                    dismiss()
                    Task { await browser.clearWebsiteData() }
                }
                Button("Cancel", role: .cancel) {}
            } message: {
                Text("You’ll have to log in again on Instagram’s page.")
            }
        }
        .preferredColorScheme(settings.appearance.colorScheme)
    }

    private func presetRow(_ preset: Preset) -> some View {
        Button { settings.select(preset) } label: {
            HStack {
                VStack(alignment: .leading, spacing: 2) {
                    Text(preset.title).foregroundStyle(Color.primary)
                    Text(preset.summary).font(.subheadline).foregroundStyle(Color.secondary)
                }
                Spacer()
                if settings.preset == preset {
                    Image(systemName: "checkmark").fontWeight(.semibold)
                }
            }
            .contentShape(.rect)
        }
        .accessibilityIdentifier("preset-\(preset.rawValue)")
        .accessibilityAddTraits(settings.preset == preset ? .isSelected : [])
    }
}
