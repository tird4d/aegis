using System.Security.Cryptography;
using System.Text;

namespace Aegis.Review.Rules;

// One claims handler who may sign in. Names are in appsettings.json, passwords never in the repo.
public record LoginUser
{
    public string Name { get; init; } = "";
    public string? Password { get; init; }
}

public static class LoginRules
{
    // The user, or null. A user without a password in the settings can never sign in.
    public static LoginUser? Find(IEnumerable<LoginUser> users, string? name, string? password)
    {
        var user = users.FirstOrDefault(u => string.Equals(u.Name, name?.Trim(), StringComparison.OrdinalIgnoreCase));
        return user?.Password is { Length: > 0 } expected && Same(expected, password ?? "") ? user : null;
    }

    // Where to go after the login: only pages of this app. Otherwise a link like
    // /login?returnUrl=https://evil.example would send people to a foreign page after a real login.
    public static string SafeReturnUrl(string? url) =>
        url is ['/', ..] and not ['/', '/' or '\\', ..] && !url.Any(char.IsControl) ? url : "/review";

    // Takes the same time for every wrong password, so the time gives no hint.
    private static bool Same(string a, string b) =>
        CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(a)), SHA256.HashData(Encoding.UTF8.GetBytes(b)));
}
