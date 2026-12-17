using System.ComponentModel.DataAnnotations;

namespace LetovoSchedule.Data;

/// <summary>
/// Сообщение обратной связи от пользователя.
/// </summary>
public class Feedback
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Введите сообщение")]
    [StringLength(2000, ErrorMessage = "Сообщение не должно превышать 2000 символов")]
    [Display(Name = "Сообщение")]
    public string Message { get; set; } = string.Empty;

    [Display(Name = "Контакт для ответа (необязательно)")]
    [StringLength(200)]
    public string? Contact { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
