using System.Text;
using System.Threading.Tasks;
using Xunit;
using FluentAssertions;
using Mvc;

namespace Semestrovka.Tests;

public class HttpResultTests
{
    private static string AsUtf8String(byte[]? bytes) =>
        bytes is null ? "" : Encoding.UTF8.GetString(bytes);

    [Fact]
    public async Task Html_Sets_ContentType_And_Writes_Body()
    {
        var res = HttpResult.Html("<h1>ok</h1>");
        var dbg = await res.ToDebugAsync();

        dbg.StatusCode.Should().Be(200);
        dbg.ContentType.Should().StartWith("text/html");
        AsUtf8String(dbg.Body).Should().Be("<h1>ok</h1>");
    }

    [Fact]
    public async Task Json_Sets_ContentType_And_Serializes()
    {
        var res = HttpResult.Json(new { a = 1 });
        var dbg = await res.ToDebugAsync();

        dbg.StatusCode.Should().Be(200);
        dbg.ContentType.Should().StartWith("application/json");
        AsUtf8String(dbg.Body).Should().Contain("\"a\":1");
    }

    [Fact]
    public async Task Redirect_Sets_302_And_Location_Header()
    {
        var res = HttpResult.Redirect("/x");
        var dbg = await res.ToDebugAsync();

        dbg.StatusCode.Should().Be(302);
        dbg.Headers.Should().ContainKey("Location")
           .WhoseValue.Should().Be("/x");

    }

    [Fact]
    public async Task Text_Sets_Code_ContentType_And_Body()
    {
        var res = HttpResult.Text(404, "not found");
        var dbg = await res.ToDebugAsync();

        dbg.StatusCode.Should().Be(404);
        dbg.ContentType.Should().StartWith("text/plain");
        AsUtf8String(dbg.Body).Should().Be("not found");
    }
}
