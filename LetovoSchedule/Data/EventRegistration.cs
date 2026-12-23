using System.ComponentModel.DataAnnotations;

namespace LetovoSchedule.Data;

/// <summary>
/// Запись пользователя на мероприятие. Уникальность (EventId, UserId)
/// гарантируется на уровне БД.
/// </summary>
public class EventRegistration
{
    public int Id { get; set; }

    public int EventId { get; set; }

    public ScheduleEvent Event { get; set; } = null!;

    public string UserId { get; set; } = string.Empty;

    public ApplicationUser User { get; set; } = null!;

    public DateTime RegisteredAt { get; set; } = DateTime.Now;
}
