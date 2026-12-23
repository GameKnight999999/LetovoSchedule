using System.ComponentModel.DataAnnotations;

namespace LetovoSchedule.Models;

/// <summary>
/// Модель формы мероприятия. Отделена от сущности ScheduleEvent,
/// чтобы форма не могла подменить служебные поля (Id, владельца, версию).
/// </summary>
public sealed class EventFormModel
{
    [Required(ErrorMessage = "Укажите дату и время мероприятия")]
    [Display(Name = "Дата и время")]
    public DateTime StartsAt { get; set; }

    [Required(ErrorMessage = "Укажите название")]
    [StringLength(200, ErrorMessage = "Название не должно превышать 200 символов")]
    [Display(Name = "Название")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите описание")]
    [StringLength(4000, ErrorMessage = "Описание не должно превышать 4000 символов")]
    [Display(Name = "Описание (поддерживается Markdown)")]
    public string Description { get; set; } = string.Empty;

    /// <summary>Тип события: школьное (только администратор) или личное.</summary>
    public bool IsPersonal { get; set; }

    /// <summary>
    /// Версия записи, с которой работает пользователь (для оптимистической блокировки).
    /// </summary>
    public uint Version { get; set; }
}
