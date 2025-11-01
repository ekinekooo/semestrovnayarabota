using Xunit;
using FluentAssertions;
using Templating;

namespace Semestrovka.Tests;

public class TemplateEngineTests
{
    [Fact]
    public void Render_Should_Replace_Simple_Variables()
    {
        var tpl = new TemplateEngine();
        var html = tpl.Render("Merhaba {{Name}}", new { Name = "Kaan" });
        html.Should().Be("Merhaba Kaan");
    }

    [Fact]
    public void Render_Should_Handle_Each_Loops()
    {
        var engine = new TemplateEngine();

        // Alias kullanma; mevcut öğeyi {{this}} ile yaz:
        var tpl = "{{#each Items}}- {{this}}\n{{/each}}";

        var html = engine.Render(tpl, new { Items = new[] { "a", "b", "c" } });


        html.Should().Be("- a\n- b\n- c\n");
    }

    [Fact]
    public void Render_Should_Handle_Simple_If()
    {
        var tpl = new TemplateEngine();
        var body = "{{#if Ok}}OK{{/if}}{{#if NotOk}}NO{{/if}}";
        var html = tpl.Render(body, new { Ok = true, NotOk = false });
        html.Should().Be("OK");
    }
}
