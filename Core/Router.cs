using System.Net;
using System.Text.RegularExpressions;
using Mvc;

public class Router
{
    private readonly List<(string method, Regex rx, Func<HttpListenerContext, Match, Task<IHttpResult>>)> _routes = new();

    public Router MapGet(string pattern, Func<HttpListenerContext, Match, Task<IHttpResult>> act)
        => Map("GET", pattern, act);

    public Router MapPost(string pattern, Func<HttpListenerContext, Match, Task<IHttpResult>> act)
        => Map("POST", pattern, act);

    private Router Map(string method, string pattern, Func<HttpListenerContext, Match, Task<IHttpResult>> act)
    {

        var rx = new Regex($"^{pattern}/?$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        _routes.Add((method, rx, act));
        return this;
    }

    public async Task<IHttpResult> DispatchAsync(HttpListenerContext ctx)
    {
        var path = ctx.Request.Url!.AbsolutePath;


        if (path.Length > 1 && path.EndsWith("/"))
            path = path.TrimEnd('/');

        foreach (var (method, rx, act) in _routes)
        {
            if (!ctx.Request.HttpMethod.Equals(method, StringComparison.OrdinalIgnoreCase))
                continue;

            var m = rx.Match(path);
            if (m.Success)
                return await act(ctx, m);
        }

        return HttpResult.Text(404, "Not Found");
    }
}
