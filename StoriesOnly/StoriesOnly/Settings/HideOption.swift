import Foundation

/// One on/off switch. The raw value is the "setting" name used in HidingRules.js.
enum HideOption: String, CaseIterable, Codable, Identifiable {
    case reelsTab, feedReels, homeFeed, explore, suggested, sponsored
    case likeCounts, comments, notifications, messages, appBanners

    var id: String { rawValue }

    var title: String {
        switch self {
        case .reelsTab: "Reels tab and Reels pages"
        case .feedReels: "Reels in the home feed"
        case .homeFeed: "Entire home feed"
        case .explore: "Explore suggestions"
        case .suggested: "Suggested posts and accounts"
        case .sponsored: "Sponsored posts"
        case .likeCounts: "Like counts"
        case .comments: "Comments"
        case .notifications: "Notifications button"
        case .messages: "Messages button"
        case .appBanners: "“Open in app” banners"
        }
    }

    var note: String? {
        switch self {
        case .homeFeed: "The stories bar stays"
        case .explore: "Search still works"
        case .messages: "Also blocks the messages pages"
        default: nil
        }
    }

    var symbol: String {
        switch self {
        case .reelsTab: "play.rectangle"
        case .feedReels: "film"
        case .homeFeed: "rectangle.stack"
        case .explore: "square.grid.3x3"
        case .suggested: "person.2"
        case .sponsored: "megaphone"
        case .likeCounts: "heart"
        case .comments: "bubble.left"
        case .notifications: "bell"
        case .messages: "paperplane"
        case .appBanners: "arrow.up.forward.app"
        }
    }
}

enum Preset: String, CaseIterable, Codable, Identifiable {
    case storiesOnly, noReels, everything, custom

    var id: String { rawValue }

    var title: String {
        switch self {
        case .storiesOnly: "Stories Only"
        case .noReels: "No Reels"
        case .everything: "Everything"
        case .custom: "Custom"
        }
    }

    var summary: String {
        switch self {
        case .storiesOnly: "Stories, search, profiles and messages"
        case .noReels: "Normal Instagram without Reels"
        case .everything: "Hides nothing"
        case .custom: "Your own switches"
        }
    }

    /// What the preset hides. `nil` for Custom, which uses the saved switches.
    var hidden: Set<HideOption>? {
        switch self {
        case .storiesOnly:
            // Likes and comments only appear on posts you open yourself from a profile.
            [.reelsTab, .feedReels, .homeFeed, .explore, .suggested, .sponsored, .notifications, .appBanners]
        case .noReels: [.reelsTab, .feedReels]
        case .everything: []
        case .custom: nil
        }
    }
}
