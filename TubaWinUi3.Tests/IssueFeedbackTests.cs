using TubaWinUi3.Services;
using Xunit;

namespace TubaWinUi3.Tests;

public class IssueFeedbackTests
{
    [Fact]
    public void TitleCannotInjectQueryParameters()
    {
        var url = IssueFeedback.Url("Bug", "  A\n B & #?+ ", "a%20b");
        Assert.Equal("https://github.com/luolangaga/tubatools/issues/new?title=%5BBug%5D%20A%20B%20%26%20%23%3F%2B&body=a%20b", url);
    }

    [Fact]
    public void ShortensWithoutSplittingEmoji()
    {
        var text = new string('字', 63) + "🎮";
        var url = IssueFeedback.Url("反馈", text + "extra", "");
        Assert.EndsWith("[反馈] " + text + "…&body=", Uri.UnescapeDataString(url));
    }
}
