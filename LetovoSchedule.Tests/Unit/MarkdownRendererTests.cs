using LetovoSchedule.Services;
using Xunit;

namespace LetovoSchedule.Tests.Unit;

public class MarkdownRendererTests
{
    private readonly MarkdownRenderer renderer = new();

    [Fact]
    public void RendersBoldAndLists()
    {
        var html = renderer.ToHtml("**Жирный**\n\n- один\n- два");

        Assert.Contains("<strong>Жирный</strong>", html);
        Assert.Contains("<li>один</li>", html);
        Assert.Contains("<li>два</li>", html);
    }

    [Fact]
    public void RawHtmlIsEscaped_NotExecuted()
    {
        var html = renderer.ToHtml("<script>alert('xss')</script> Привет");

        Assert.DoesNotContain("<script>", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("&lt;script&gt;", html);
    }

    [Fact]
    public void EmptyMarkdown_ReturnsEmptyString()
    {
        Assert.Equal(string.Empty, renderer.ToHtml(null));
        Assert.Equal(string.Empty, renderer.ToHtml("   "));
        Assert.Equal(string.Empty, renderer.ToPlainText(""));
    }

    [Fact]
    public void PlainText_StripsMarkdown()
    {
        var text = renderer.ToPlainText("## Заголовок\n\n**Важно**: *скоро*");

        Assert.Contains("Заголовок", text);
        Assert.Contains("Важно", text);
        Assert.DoesNotContain("**", text);
        Assert.DoesNotContain("##", text);
    }
}
