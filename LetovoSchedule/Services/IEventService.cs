using System.Security.Claims;
using LetovoSchedule.Data;

namespace LetovoSchedule.Services;

public sealed record EventFilter(
    string? Search = null,
    EventTimeFilter Time = EventTimeFilter.All,
    EventScopeFilter Scope = EventScopeFilter.All,
    DateTime? From = null,
    DateTime? To = null);

public enum EventTimeFilter
{
    All,
    Upcoming,
    Past
}

public enum EventScopeFilter
{
    All,
    SchoolOnly,
    PersonalOnly
}

public sealed record EventWithCount(ScheduleEvent Event, int RegistrationsCount, bool IsRegistered);

/// <summary>
/// Бизнес-логика работы с мероприятиями.
/// </summary>
public interface IEventService
{
    /// <summary>
    /// Видимые пользователю события: все школьные и только собственные личные.
    /// </summary>
    Task<IReadOnlyList<EventWithCount>> GetEventsAsync(EventFilter filter, string? currentUserId, CancellationToken ct = default);

    /// <summary>Событие по Id, если оно видимо пользователю (иначе null).</summary>
    Task<EventWithCount?> GetEventAsync(int id, string? currentUserId, CancellationToken ct = default);

    /// <summary>Создать школьное событие (только администратор).</summary>
    Task<ServiceResult<int>> CreateEventAsync(string title, DateTime startsAt, string description, ClaimsPrincipal actor, CancellationToken ct = default);

    /// <summary>Создать личное событие (только для себя).</summary>
    Task<ServiceResult<int>> CreatePersonalEventAsync(string title, DateTime startsAt, string description, ClaimsPrincipal actor, CancellationToken ct = default);

    /// <summary>Изменить событие: своё личное или школьное (администратор).</summary>
    Task<ServiceResult> UpdateEventAsync(int id, string title, DateTime startsAt, string description, uint version, ClaimsPrincipal actor, CancellationToken ct = default);

    Task<ServiceResult> DeleteEventAsync(int id, ClaimsPrincipal actor, CancellationToken ct = default);

    /// <summary>Записаться на школьное мероприятие (на личные записываться нельзя).</summary>
    Task<ServiceResult> RegisterAsync(int eventId, ClaimsPrincipal actor, CancellationToken ct = default);
    Task<ServiceResult> UnregisterAsync(int eventId, ClaimsPrincipal actor, CancellationToken ct = default);
}
