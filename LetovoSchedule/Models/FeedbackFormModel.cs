using System.ComponentModel.DataAnnotations;

namespace LetovoSchedule.Models;

/// <summary>
/// Модель формы обратной связи. Отделена от сущности Feedback.
/// </summary>
public sealed class FeedbackFormModel
{
    [Required(ErrorMessage = "Введите сообщение")]
    [StringLength(2000, ErrorMessage = "Сообщение не должно превышать 2000 символов")]
    [Display(Name = "Сообщение")]
    public string Message { get; set; } = string.Empty;

    [Display(Name = "Контакт для ответа (необязательно)")]
    [StringLength(200, ErrorMessage = "Контакт не должен превышать 200 символов")]
    public string? Contact { get; set; }
}
