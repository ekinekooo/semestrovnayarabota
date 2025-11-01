using System.Net;
using Mvc;
using Templating;
using Core;

namespace Controllers;

public class HomeController
{
    private readonly TemplateEngine _tpl;
    public HomeController(TemplateEngine tpl) => _tpl = tpl;

    public Task<IHttpResult> Index(HttpListenerContext ctx)
    {
        var nav = NavFlags(ctx);
        var model = new
        {
            Title = "TravelLite",
            nav.IsLoggedIn,
            nav.IsLoggedOut,
            nav.UserEmail
        };


        return View(ctx, "home_index.html", model);
    }

    private static (bool IsLoggedIn, bool IsLoggedOut, string UserEmail) NavFlags(HttpListenerContext ctx)
    {
        var ok = Auth.TryGetUser(ctx.Request, out _, out var mail, out _);
        return (ok, !ok, mail ?? "");
    }

    private Task<IHttpResult> View(HttpListenerContext ctx, string name, object? model = null)
    {
        model ??= new { };

        var body = File.ReadAllText(Path.Combine("Views", name));
        var layout = File.ReadAllText(Path.Combine("Views", "layout.html"));

        var inner = _tpl.Render(body, model);

        var page = layout
            .Replace("{{Body}}", inner)
            .Replace("{{NavAuth}}", Nav.Build(ctx));

        var html = _tpl.Render(page, model);

        return Task.FromResult<IHttpResult>(HttpResult.Html(html));
    }
}
