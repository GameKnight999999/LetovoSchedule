using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using LetovoSchedule.Authorization;

namespace LetovoSchedule.Data;

/// <summary>
/// Запись расписания: мероприятие школы.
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

    [Required(ErrorMessage = "Укажите описание")]
    [StringLength(4000, ErrorMessage = "Описание не должно превышать 4000 символов")]
    [Display(Name = "Описание")]
    public string Description { get; set; } = string.Empty;

    /// <summary>Автор записи (внешний ключ на AspNetUsers).</summary>
    public string CreatedByUserId { get; set; } = string.Empty;

    /// <summary>
    /// Токен версии (optimistic concurrency). В PostgreSQL хранится
    /// в системном столбце xmin, поэтому не требует ручного изменения.
    /// </summary>
    public uint Version { get; set; }

    [NotMapped]
    string? IOwnedResource.OwnerUserId => CreatedByUserId;
}
