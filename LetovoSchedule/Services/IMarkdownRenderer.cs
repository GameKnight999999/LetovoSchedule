namespace LetovoSchedule.Services;

/// <summary>
/// Преобразование Markdown-описания события в безопасный HTML и текст.
/// </summary>
public interface IMarkdownRenderer
{
    /// <summary>Рендер Markdown в HTML. Сырой HTML на входе отключается (защита от XSS).</summary>
    string ToHtml(string? markdown);

    /// <summary>Краткий текст без разметки для превью в списке.</summary>
    string ToPlainText(string? markdown);
}
