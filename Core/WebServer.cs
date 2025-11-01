using System.Net;

namespace Core;

public class WebServer
{
    private readonly HttpListener _listener = new();
    private readonly Router _router;
    private readonly string _wwwroot;

    public WebServer(string[] prefixes, Router router, string wwwroot)
    {
        foreach (var p in prefixes) _listener.Prefixes.Add(p);
        _router = router; _wwwroot = wwwroot;
    }

    public async Task StartAsync(CancellationToken ct = default)
    {
        _listener.Start();
        while (!ct.IsCancellationRequested)
        {
            var ctx = await _listener.GetContextAsync();
            _ = Task.Run(() => Handle(ctx));
        }
    }

    private async Task Handle(HttpListenerContext ctx)
    {
        try
        {
            if (TryStatic(ctx)) return;
            var result = await _router.DispatchAsync(ctx);
            await result.ExecuteAsync(ctx);
        }
        catch (Exception ex)
        {
            await ErrorHandler.WriteError(ctx, ex);
        }
    }

    private bool TryStatic(HttpListenerContext ctx)
    {
        var path = ctx.Request.Url!.AbsolutePath;
        if (path.StartsWith("/css/") || path.StartsWith("/js/") || path.StartsWith("/img/"))
        {
            var full = Path.Combine(_wwwroot, path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(full))
            {
                var bytes = File.ReadAllBytes(full);
                ctx.Response.ContentType = GetContentType(full);
                ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
                ctx.Response.Close();
                return true;
            }
        }
        return false;
    }

    private static string GetContentType(string f) =>
        Path.GetExtension(f).ToLower() switch
        {
            ".css" => "text/css",
            ".js" => "application/javascript",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".svg" => "image/svg+xml",
            _ => "text/plain"
        };
}
