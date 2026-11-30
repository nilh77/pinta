namespace Pinta.Modules.Notifications.Features.Push;

/// <summary>
/// The browsers' push services the server may call (SEC-01): a subscription endpoint is a URL the browser hands over,
/// so anything else would let a user make the server connect wherever they like. HTTPS on the default port only.
/// </summary>
public static class PushServices
{
    /// <summary>Chrome and Edge on Android (FCM), Firefox, Safari and Edge on Windows (WNS).</summary>
    private static readonly string[] Hosts =
    [
        "fcm.googleapis.com",
        "updates.push.services.mozilla.com",
        "web.push.apple.com",
    ];

    /// <summary>Services published as a family of hosts (WNS answers on regional subdomains).</summary>
    private static readonly string[] HostSuffixes = [".notify.windows.com", ".push.apple.com"];

    /// <summary>Subscriptions per user: phones and computers of one person, with room for reinstalls.</summary>
    public const int MaxPerUser = 10;

    public static bool IsAllowed(string? endpoint) =>
        Uri.TryCreate(endpoint, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && uri.IsDefaultPort
        && string.IsNullOrEmpty(uri.UserInfo)
        && uri.HostNameType == UriHostNameType.Dns
        && (Hosts.Contains(uri.IdnHost, StringComparer.OrdinalIgnoreCase)
            || HostSuffixes.Any(suffix => uri.IdnHost.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)));
}
