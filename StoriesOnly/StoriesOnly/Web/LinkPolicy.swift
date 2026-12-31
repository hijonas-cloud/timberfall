import Foundation

/// Decides where a page may open: inside the app, or in Safari.
enum LinkPolicy {
    enum Decision: Equatable {
        case openHere
        case openInstead(URL)     // load this address here instead
        case openOutside(URL)     // Safari, Phone, Mail...
        case ignore
    }

    /// - Parameters:
    ///   - isTap: the user tapped a normal link (not a redirect or a form).
    ///   - current: the page that is open now.
    static func decide(url: URL, isTap: Bool, current: URL?, hideAppLinks: Bool) -> Decision {
        switch url.scheme?.lowercased() {
        case "http", "https": break
        case "about", "blob", "data": return .openHere
        case "tel", "mailto", "sms", "facetime": return .openOutside(url)
        default: return .ignore   // instagram://, fb:// and other "open the app" links
        }
        guard let host = url.host()?.lowercased() else { return .ignore }

        // Instagram wraps outside links in l.instagram.com/?u=<real address>.
        if host == "l.instagram.com" {
            guard let target = wrappedLink(in: url) else { return .openOutside(url) }
            return belongs(target.host(), to: "instagram.com") ? .openInstead(target) : .openOutside(target)
        }
        if belongs(host, to: "instagram.com") { return .openHere }

        if host == "apps.apple.com" || host == "itunes.apple.com" {
            return hideAppLinks ? .ignore : .openOutside(url)
        }
        if isLoginPage(url) { return .openHere }
        // During login or a security check, follow redirects wherever they go,
        // but still open links you tap (such as "Terms") in Safari.
        if !isTap, let current, isLoginPage(current) { return .openHere }
        return .openOutside(url)
    }

    static func belongs(_ host: String?, to domain: String) -> Bool {
        guard let host = host?.lowercased() else { return false }
        return host == domain || host.hasSuffix("." + domain)
    }

    /// Login and security pages of Instagram and its owner, Meta.
    static func isLoginPage(_ url: URL) -> Bool {
        let path = url.path().lowercased()
        if belongs(url.host(), to: "instagram.com") {
            return ["/accounts/", "/challenge", "/auth_platform", "/two_factor", "/oauth", "/consent", "/fxcal"]
                .contains { path.hasPrefix($0) } && !path.hasPrefix("/accounts/activity")
        }
        if belongs(url.host(), to: "facebook.com") || belongs(url.host(), to: "meta.com") {
            return ["login", "oauth", "dialog", "oidc", "checkpoint", "recover", "two_step", "two_factor",
                    "auth_platform", "challenge", "captcha", "consent"]
                .contains { path.contains($0) }
        }
        return false
    }

    private static func wrappedLink(in url: URL) -> URL? {
        guard let value = URLComponents(url: url, resolvingAgainstBaseURL: false)?
            .queryItems?.first(where: { $0.name == "u" })?.value,
            let target = URL(string: value), ["http", "https"].contains(target.scheme?.lowercased() ?? "")
        else { return nil }
        return target
    }
}
