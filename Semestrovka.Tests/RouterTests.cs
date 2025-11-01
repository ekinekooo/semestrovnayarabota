using System.Text.RegularExpressions;
using Xunit;
using FluentAssertions;

namespace Semestrovka.Tests;

public class RouterTests
{

    private static readonly Regex HotelsDetails = new Regex(@"^/hotels/([0-9]+)$", RegexOptions.Compiled);
    private static readonly Regex Root = new Regex(@"^/$", RegexOptions.Compiled);

    [Fact]
    public void HotelsDetails_Pattern_Should_Capture_Id()
    {
        var m = HotelsDetails.Match("/hotels/42");

        m.Success.Should().BeTrue();
        m.Groups[1].Value.Should().Be("42");
    }

    [Fact]
    public void Root_Pattern_Should_Match_Exact_Slash()
    {
        var m1 = Root.Match("/");
        var m2 = Root.Match("/anything");

        m1.Success.Should().BeTrue();
        m2.Success.Should().BeFalse();
    }

    [Fact]
    public void HotelsDetails_Pattern_Should_Reject_NonNumeric()
    {
        HotelsDetails.IsMatch("/hotels/abc").Should().BeFalse();
        HotelsDetails.IsMatch("/hotels/123/extra").Should().BeFalse();
        HotelsDetails.IsMatch("/hotel/123").Should().BeFalse(); // yanlış path
    }
}
