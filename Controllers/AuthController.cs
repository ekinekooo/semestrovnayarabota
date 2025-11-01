using System.Net;
using System.Text.RegularExpressions;
using System.Linq;
using Mvc;
using Orm;
using Domain;
using Templating;
using Core;

namespace Controllers;

public class AuthController
{
    private readonly Repository<User> _users;
    private readonly TemplateEngine _tpl;
    public AuthController(Repository<User> users, TemplateEngine tpl) { _users = users; _tpl = tpl; }

    public Task<IHttpResult> LoginPage(HttpListenerContext ctx)
    {
        var returnUrl = ctx.Request.QueryString["returnUrl"] ?? "";
        var nav = NavFlags(ctx);
        return View(ctx, "auth_login.html",
            new { Title = "Giriş", ReturnUrl = returnUrl, nav.IsLoggedIn, nav.IsLoggedOut, nav.UserEmail });
    }

    public async Task<IHttpResult> Login(HttpListenerContext ctx)
    {
        var form = await ReadForm(ctx);
        var email = (form.GetValueOrDefault("email") ?? "").Trim().ToLowerInvariant();
        var pass = form.GetValueOrDefault("password") ?? "";

        var returnUrl = ctx.Request.QueryString["returnUrl"];
        if (string.IsNullOrWhiteSpace(returnUrl)) returnUrl = form.GetValueOrDefault("returnUrl");

        var adminEmail = Environment.GetEnvironmentVariable("ADMIN_EMAIL") ?? "admin@demo.local";
        var adminPass = Environment.GetEnvironmentVariable("ADMIN_PASS") ?? "admin";
        if (email == adminEmail && pass == adminPass)
        {
            Auth.SetCookie(ctx.Response, 0, adminEmail, "admin");
            return HttpResult.Redirect("/admin");
        }

        if (!Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]+$"))
        {
            var nav = NavFlags(ctx);
            return await View(ctx, "auth_login.html",
                new { Title = "Giriş", Error = "E-posta geçersiz", ReturnUrl = returnUrl ?? "", nav.IsLoggedIn, nav.IsLoggedOut, nav.UserEmail });
        }

        var user = (await _users.AllAsync()).FirstOrDefault(u => u.Email == email);
        if (user == null || !BCrypt.Net.BCrypt.Verify(pass, user.PasswordHash))
        {
            var nav = NavFlags(ctx);
            return await View(ctx, "auth_login.html",
                new { Title = "Giriş", Error = "Bilgiler hatalı", ReturnUrl = returnUrl ?? "", nav.IsLoggedIn, nav.IsLoggedOut, nav.UserEmail });
        }

        Auth.SetCookie(ctx.Response, user.Id, user.Email, user.Role);
        if (IsSafeReturnUrl(returnUrl) && user.Role != "admin") return HttpResult.Redirect(returnUrl!);
        return user.Role == "admin" ? HttpResult.Redirect("/admin") : HttpResult.Redirect("/");
    }

    public Task<IHttpResult> RegisterPage(HttpListenerContext ctx)
    {
        var returnUrl = ctx.Request.QueryString["returnUrl"] ?? "";
        var nav = NavFlags(ctx);
        return View(ctx, "auth_register.html",
            new { Title = "Kayıt", ReturnUrl = returnUrl, nav.IsLoggedIn, nav.IsLoggedOut, nav.UserEmail });
    }

    public async Task<IHttpResult> Register(HttpListenerContext ctx)
    {
        var f = await ReadForm(ctx);
        var email = (f.GetValueOrDefault("email") ?? "").Trim().ToLowerInvariant();
        var pass = f.GetValueOrDefault("password") ?? "";
        var pass2 = f.GetValueOrDefault("password2") ?? "";

        var returnUrl = ctx.Request.QueryString["returnUrl"];
        if (string.IsNullOrWhiteSpace(returnUrl)) returnUrl = f.GetValueOrDefault("returnUrl");

        if (pass != pass2 || !Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]+$") || pass.Length < 6)
        {
            var err = pass != pass2 ? "Şifreler eşleşmiyor"
                    : pass.Length < 6 ? "Şifre en az 6 karakter"
                    : "E-posta geçersiz";

            var nav = NavFlags(ctx);
            return await View(ctx, "auth_register.html",
                new { Title = "Kayıt", Error = err, ReturnUrl = returnUrl ?? "", nav.IsLoggedIn, nav.IsLoggedOut, nav.UserEmail });
        }

        var exists = (await _users.AllAsync()).Any(u => u.Email == email);
        if (exists)
        {
            var nav = NavFlags(ctx);
            return await View(ctx, "auth_register.html",
                new { Title = "Kayıt", Error = "Bu e-posta zaten kayıtlı", ReturnUrl = returnUrl ?? "", nav.IsLoggedIn, nav.IsLoggedOut, nav.UserEmail });
        }

        var user = new User { Email = email, PasswordHash = BCrypt.Net.BCrypt.HashPassword(pass), Role = "customer" };
        await _users.InsertAsync(user);
        user = (await _users.AllAsync()).First(u => u.Email == email);

        Auth.SetCookie(ctx.Response, user.Id, user.Email, user.Role);
        if (IsSafeReturnUrl(returnUrl)) return HttpResult.Redirect(returnUrl!);
        return HttpResult.Redirect("/");
    }

    public Task<IHttpResult> Logout(HttpListenerContext ctx)
    { Auth.ClearCookie(ctx.Response); return Task.FromResult<IHttpResult>(HttpResult.Redirect("/")); }

    // helpers
    private Task<IHttpResult> View(HttpListenerContext ctx, string name, object? model = null)
    {
        model ??= new { };
        var body = File.ReadAllText(Path.Combine("Views", name));
        var layout = File.ReadAllText(Path.Combine("Views", "layout.html"));
        var inner = _tpl.Render(body, model);
        var page = layout.Replace("{{Body}}", inner).Replace("{{NavAuth}}", Nav.Build(ctx));
        var html = _tpl.Render(page, model);
        return Task.FromResult<IHttpResult>(HttpResult.Html(html));
    }

    private static async Task<Dictionary<string, string>> ReadForm(HttpListenerContext ctx)
    {
        using var sr = new StreamReader(ctx.Request.InputStream, ctx.Request.ContentEncoding);
        var raw = await sr.ReadToEndAsync();
        var d = new Dictionary<string, string>();
        foreach (var p in raw.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = p.Split('=', 2);
            var k = Uri.UnescapeDataString(kv[0].Replace('+', ' '));
            var v = kv.Length > 1 ? Uri.UnescapeDataString(kv[1].Replace('+', ' ')) : "";
            d[k] = v;
        }
        return d;
    }

    private static bool IsSafeReturnUrl(string? url) =>
        !string.IsNullOrWhiteSpace(url) && url!.StartsWith("/") && !url.StartsWith("//") && !url.StartsWith("/\\");

    private static (bool IsLoggedIn, bool IsLoggedOut, string UserEmail) NavFlags(HttpListenerContext ctx)
    {
        var ok = Auth.TryGetUser(ctx.Request, out _, out var mail, out _);
        return (ok, !ok, mail ?? "");
    }
}
