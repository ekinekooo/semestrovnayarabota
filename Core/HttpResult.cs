using System.Net;
using System.Text;
using System.Text.Json;

namespace Mvc;

// --- Genel kontrat ---
public interface IHttpResult
{
    Task ExecuteAsync(HttpListenerContext ctx);
}


public static class HttpResult
{
    public static IHttpResult Html(string html) => new HtmlResult(html);
    public static IHttpResult Json(object data) => new JsonResult(data);
    public static IHttpResult Redirect(string url) => new RedirectResult(url);
    public static IHttpResult Text(int code, string text) => new TextResult(code, text);
}

/*================  İç yardımcılar (Core)  =================*/
internal interface IResponseLike
{
    int StatusCode { get; set; }
    string? ContentType { get; set; }
    void AddHeader(string name, string value);
    Stream OutputStream { get; }
    void Close();
}


internal readonly struct RealResponseAdapter : IResponseLike
{
    private readonly HttpListenerResponse _res;
    public RealResponseAdapter(HttpListenerResponse res) => _res = res;

    public int StatusCode { get => _res.StatusCode; set => _res.StatusCode = value; }
    public string? ContentType { get => _res.ContentType; set => _res.ContentType = value; }
    public void AddHeader(string name, string value) => _res.AddHeader(name, value);
    public Stream OutputStream => _res.OutputStream;
    public void Close() => _res.Close();
}

/*================== Sonuç tipleri ========================*/

sealed class HtmlResult : IHttpResult
{
    private readonly string _html;
    public HtmlResult(string html) => _html = html;

    public async Task ExecuteAsync(HttpListenerContext ctx)
    {
        await WriteAsync(new RealResponseAdapter(ctx.Response));
    }

    private async Task WriteAsync(IResponseLike res)
    {
        res.StatusCode = 200;
        res.ContentType = "text/html; charset=utf-8";
        var bytes = Encoding.UTF8.GetBytes(_html);
        await res.OutputStream.WriteAsync(bytes);
        res.Close();
    }


    internal Task WriteForTestAsync(IResponseLike res) => WriteAsync(res);
}

sealed class JsonResult : IHttpResult
{
    private readonly object _data;
    public JsonResult(object data) => _data = data;

    public async Task ExecuteAsync(HttpListenerContext ctx)
    {
        await WriteAsync(new RealResponseAdapter(ctx.Response));
    }

    private async Task WriteAsync(IResponseLike res)
    {
        res.StatusCode = 200;
        res.ContentType = "application/json; charset=utf-8";
        var json = JsonSerializer.Serialize(_data);
        var bytes = Encoding.UTF8.GetBytes(json);
        await res.OutputStream.WriteAsync(bytes);
        res.Close();
    }

    internal Task WriteForTestAsync(IResponseLike res) => WriteAsync(res);
}

sealed class RedirectResult : IHttpResult
{
    private readonly string _url;
    public RedirectResult(string url) => _url = url;

    public Task ExecuteAsync(HttpListenerContext ctx)
    {

        var res = new RealResponseAdapter(ctx.Response);
        Write(res);
        return Task.CompletedTask;
    }

    private void Write(IResponseLike res)
    {
        res.StatusCode = 302;
        res.AddHeader("Location", _url);
        res.Close();
    }

    internal void WriteForTest(IResponseLike res) => Write(res);
}

sealed class TextResult : IHttpResult
{
    private readonly int _code;
    private readonly string _text;
    public TextResult(int code, string text) { _code = code; _text = text; }

    public async Task ExecuteAsync(HttpListenerContext ctx)
    {
        await WriteAsync(new RealResponseAdapter(ctx.Response));
    }

    private async Task WriteAsync(IResponseLike res)
    {
        res.StatusCode = _code;
        res.ContentType = "text/plain; charset=utf-8";
        var bytes = Encoding.UTF8.GetBytes(_text);
        await res.OutputStream.WriteAsync(bytes);
        res.Close();
    }

    internal Task WriteForTestAsync(IResponseLike res) => WriteAsync(res);
}

/*  ============== Testler için Debug Yardımcısı ============*/

public sealed class HttpResultDebugView
{
    public int StatusCode { get; init; }
    public string? ContentType { get; init; }
    public Dictionary<string, string> Headers { get; init; } = new();
    public byte[] Body { get; init; } = Array.Empty<byte>();
}

public static class HttpResultDebugExtensions
{

    private sealed class FakeResponse : IResponseLike
    {
        public int StatusCode { get; set; } = 200;
        public string? ContentType { get; set; }
        public MemoryStream Buffer { get; } = new();
        public Dictionary<string, string> Headers { get; } = new();

        public void AddHeader(string name, string value) => Headers[name] = value;
        public Stream OutputStream => Buffer;
        public void Close() { /* no-op */ }
    }

    /// IHttpResult -> Debug görüntüsü
    public static async Task<HttpResultDebugView> ToDebugAsync(this IHttpResult result)
    {
        var sink = new FakeResponse();

        switch (result)
        {
            case HtmlResult r: await r.WriteForTestAsync(sink); break;
            case JsonResult r: await r.WriteForTestAsync(sink); break;
            case TextResult r: await r.WriteForTestAsync(sink); break;
            case RedirectResult r: r.WriteForTest(sink); break;
            default:
                throw new NotSupportedException("Debug için desteklenmeyen IHttpResult türü.");
        }

        return new HttpResultDebugView
        {
            StatusCode = sink.StatusCode,
            ContentType = sink.ContentType,
            Headers = new Dictionary<string, string>(sink.Headers),
            Body = sink.Buffer.ToArray()
        };
    }
}
