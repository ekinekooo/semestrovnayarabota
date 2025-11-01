using System.Net;

namespace Core;

public static class Nav
{

  public static string Build(HttpListenerContext ctx) => Build(ctx.Request);


  public static string Build(HttpListenerRequest req)
  {
    if (Auth.TryGetUser(req, out var userId, out var email, out var role))
    {
      if (string.Equals(role, "admin", StringComparison.OrdinalIgnoreCase))
      {
        return @"
                  <a href=""/admin"" class=""chip""><span>🛠️</span> Admin Paneli</a>
                  <a href=""/auth/logout"" class=""chip""><span>↩︎</span> Çıkış</a>
                ";
      }

      return @"
              <a href=""/account"" class=""chip""><span>👤</span> Hesabım</a>
              <a href=""/bookings"" class=""chip""><span>🧾</span> Rezervasyonlarım</a>
            ";
    }

    return @"
          <a href=""/auth/login"" class=""chip""><span>👤</span> Giriş</a>
          <a href=""/auth/register"" class=""chip""><span>✍️</span> Kayıt Ol</a>
        ";
  }
}
