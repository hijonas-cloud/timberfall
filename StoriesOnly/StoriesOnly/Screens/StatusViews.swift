import SwiftUI

struct LoadingView: View {
    var body: some View {
        VStack(spacing: 16) {
            ProgressView().controlSize(.large)
            Text("Opening Instagram…").foregroundStyle(.secondary)
        }
        .frame(maxWidth: .infinity, maxHeight: .infinity)
        .background(Color(.systemBackground))
    }
}

struct OfflineView: View {
    let retry: () -> Void

    var body: some View {
        ContentUnavailableView {
            Label("Can’t reach Instagram", systemImage: "wifi.slash")
        } description: {
            Text("Check your internet connection. The page opens by itself when you’re back online.")
        } actions: {
            Button("Try again", action: retry).buttonStyle(.borderedProminent)
        }
        .background(Color(.systemBackground))
    }
}

struct TimeLimitView: View {
    @Environment(TimeLimit.self) private var timeLimit

    var body: some View {
        VStack(spacing: 20) {
            Spacer()
            Image(systemName: "cup.and.saucer.fill")
                .font(.system(size: 56))
                .foregroundStyle(.orange)
                .accessibilityHidden(true)
            Text("That’s your time for today")
                .font(.title.bold())
            Text("You’ve spent ^[\(timeLimit.usedMinutes) minute](inflect: true) here. The stories will still be around later.")
                .foregroundStyle(.secondary)
            Spacer()
            Button { timeLimit.addFiveMinutes() } label: {
                Text("5 more minutes").frame(maxWidth: .infinity)
            }
            .buttonStyle(.borderedProminent)
            .controlSize(.large)
            Button("Turn off the limit for today") { timeLimit.turnOffForToday() }
                .padding(.bottom, 24)
        }
        .multilineTextAlignment(.center)
        .padding(.horizontal, 32)
        .frame(maxWidth: .infinity, maxHeight: .infinity)
        .background(Color(.systemBackground))
        .accessibilityAddTraits(.isModal)
    }
}
