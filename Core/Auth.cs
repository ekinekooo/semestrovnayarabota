using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Linq;

namespace Core;

public static class Auth
{
    private static readonly string Secret =
        Environment.GetEnvironmentVariable("AUTH_SECRET") ?? "dev-secret-change-me";


    public static void SetCookie(HttpListenerResponse res, int userId, string email, string role, TimeSpan? ttl = null)
    {
        ttl ??= TimeSpan.FromHours(12);
        var exp = DateTimeOffset.UtcNow.Add(ttl.Value);
        var payload = $"{userId}|{email}|{role}|{exp.ToUnixTimeSeconds()}";
        var token = Convert.ToBase64String(Encoding.UTF8.GetBytes(payload)) + "." + Sign(payload);


        var cookie = $"auth={token}; Path=/; HttpOnly; SameSite=Lax; Expires={exp.UtcDateTime:R}; Max-Age={(int)ttl.Value.TotalSeconds}";
        res.AddHeader("Set-Cookie", cookie);
    }


    public static void ClearCookie(HttpListenerResponse res)
    {
        res.AddHeader("Set-Cookie", "auth=; Path=/; HttpOnly; SameSite=Lax; Expires=Thu, 01 Jan 1970 00:00:00 GMT; Max-Age=0");
    }


    public static bool TryGetUser(HttpListenerRequest req, out int userId, out string email, out string role)
    {
        userId = 0; email = ""; role = "";

        var rawCookie = req.Headers["Cookie"];
        if (string.IsNullOrEmpty(rawCookie)) return false;


        var authPair = rawCookie.Split(';')
                                .Select(s => s.Trim())
                                .FirstOrDefault(s => s.StartsWith("auth="));
        if (authPair is null) return false;

        var value = authPair.Substring("auth=".Length);
        var parts = value.Split('.', 2);
        if (parts.Length != 2) return false;

        string payload;
        try
        {
            payload = Encoding.UTF8.GetString(Convert.FromBase64String(parts[0]));
        }
        catch
        {
            return false;
        }

        if (!TimingSafeEquals(Sign(payload), parts[1])) return false;

        var f = payload.Split('|');
        if (f.Length != 4) return false;

        if (!int.TryParse(f[0], out userId)) return false;
        email = f[1];
        role = f[2];

        if (!long.TryParse(f[3], out var expUnix)) return false;
        var nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return nowUnix <= expUnix;
    }

    public static bool IsAdmin(HttpListenerRequest req)
        => TryGetUser(req, out _, out _, out var role) && role == "admin";

    // --- helpers ---

    private static string Sign(string data)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(Secret));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(data))).ToLowerInvariant();
    }


    private static bool TimingSafeEquals(string a, string b)
    {
        if (a.Length != b.Length) return false;
        var diff = 0;
        for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
        return diff == 0;
    }
}
