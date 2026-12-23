using Markdig;

namespace LetovoSchedule.Services;

/// <summary>
/// Рендер Markdown через Markdig. Конвейер собирается с DisableHtml():
/// теги из пользовательского ввода экранируются и не попадают в HTML как разметка,
/// поэтому описание события нельзя использовать для XSS.
/// </summary>
public sealed class MarkdownRenderer : IMarkdownRenderer
{
    private readonly MarkdownPipeline pipeline = new MarkdownPipelineBuilder()
        .DisableHtml()
        .UseAutoLinks()
        .Build();

    public string ToHtml(string? markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return string.Empty;
        }

        return Markdown.ToHtml(markdown, pipeline);
    }

    public string ToPlainText(string? markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return string.Empty;
        }

        return Markdown.ToPlainText(markdown, pipeline).Trim();
    }
}
