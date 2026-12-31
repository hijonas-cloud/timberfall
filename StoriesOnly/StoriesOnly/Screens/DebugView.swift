import SwiftUI

/// Shows which rules found something on the open page. A rule that stays at 0 on
/// a page where it should work probably needs an update in HidingRules.js.
struct DebugView: View {
    @Environment(BrowserModel.self) private var browser
    @Environment(SettingsStore.self) private var settings

    var body: some View {
        List {
            if let error = browser.engineError {
                Section("Problem") {
                    Label(error, systemImage: "exclamationmark.triangle").foregroundStyle(.red)
                }
            }

            Section {
                LabeledContent("Page", value: browser.path)
                if browser.isSafePage { Text("Login or security page: nothing is hidden here.") }
                if browser.isBlockingPaused { Text("Page blocking is paused. Change any switch to resume.") }
            } footer: {
                Text("“Now” is what’s hidden on this page. “Most” is the highest number since the page loaded.")
            }

            ForEach(HideOption.allCases) { option in
                let rules = browser.ruleStatuses.filter { $0.setting == option.rawValue }
                Section {
                    ForEach(rules) { rule in row(rule, isOn: settings.hidden.contains(option)) }
                } header: {
                    Text(option.title)
                }
            }

            Section("Blocked pages") {
                if browser.blockedPages.isEmpty { Text("None yet").foregroundStyle(.secondary) }
                ForEach(browser.blockedPages) { page in
                    LabeledContent(page.rule) { Text(page.time, style: .time) }
                }
            }
        }
        .navigationTitle("Debug")
        .navigationBarTitleDisplayMode(.inline)
    }

    private func row(_ rule: RuleStatus, isOn: Bool) -> some View {
        VStack(alignment: .leading, spacing: 4) {
            HStack {
                Image(systemName: symbol(rule, isOn: isOn))
                    .foregroundStyle(!rule.error.isEmpty ? .red : rule.now > 0 ? .green : .secondary)
                    .accessibilityHidden(true)
                Text(rule.id).font(.callout.monospaced())
                Spacer()
                Text(isOn ? "Now \(rule.now) · Most \(rule.most)" : "Off")
                    .font(.footnote.monospacedDigit())
                    .foregroundStyle(.secondary)
            }
            if !rule.error.isEmpty { Text(rule.error).font(.footnote).foregroundStyle(.red) }
        }
    }

    private func symbol(_ rule: RuleStatus, isOn: Bool) -> String {
        if !rule.error.isEmpty { return "xmark.octagon.fill" }
        if !isOn { return "circle.slash" }
        return rule.now > 0 ? "checkmark.circle.fill" : "circle"
    }
}
