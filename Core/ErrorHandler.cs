using System.Net;
using System.Text;

namespace Core
{
    public static class ErrorHandler
    {
        public static async Task WriteError(HttpListenerContext ctx, Exception ex)
        {
            ctx.Response.StatusCode = 500;
            var html = $"<h1>Sunucu Hatası</h1>" +
                       $"<pre>{WebUtility.HtmlEncode(ex.ToString())}</pre>" +
                       $"<a href='/'>Ana sayfa</a>";
            var bytes = Encoding.UTF8.GetBytes(html);


            await ctx.Response.OutputStream.WriteAsync(bytes, 0, bytes.Length);
            ctx.Response.Close();
        }
    }
}
