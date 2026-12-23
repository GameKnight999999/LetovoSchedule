using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using LetovoSchedule.Authorization;

namespace LetovoSchedule.Data;

/// <summary>
/// Область видимости события: школьное видят все, личное — только владелец.
/// </summary>
public enum EventScope
{
    School = 0,
    Personal = 1
}

/// <summary>
/// Запись расписания: школьное или личное мероприятие.
/// Полное описание хранится в Markdown и рендерится в HTML на странице события.
/// </summary>
public class ScheduleEvent : IOwnedResource
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Укажите дату и время мероприятия")]
    [Display(Name = "Дата и время")]
    public DateTime StartsAt { get; set; }

    [Required(ErrorMessage = "Укажите название")]
    [StringLength(200, ErrorMessage = "Название не должно превышать 200 символов")]
    [Display(Name = "Название")]
    public string Title { get; set; } = string.Empty;

    /// <summary>Описание в формате Markdown (не рендерится при вводе).</summary>
    [Required(ErrorMessage = "Укажите описание")]
    [StringLength(4000, ErrorMessage = "Описание не должно превышать 4000 символов")]
    [Display(Name = "Описание (Markdown)")]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "Тип события")]
    public EventScope Scope { get; set; } = EventScope.School;

    /// <summary>Владелец записи: автор личного события или администратор школьного.</summary>
    public string OwnerUserId { get; set; } = string.Empty;

    /// <summary>
    /// Токен версии (optimistic concurrency). В PostgreSQL хранится
    /// в системном столбце xmin, поэтому не требует ручного изменения.
    /// </summary>
    public uint Version { get; set; }

    [NotMapped]
    string? IOwnedResource.OwnerUserId => OwnerUserId;
}
