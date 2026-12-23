using System.Security.Claims;
using LetovoSchedule.Data;

namespace LetovoSchedule.Services;

public sealed record EventFilter(string? Search = null, EventTimeFilter Time = EventTimeFilter.All);

public enum EventTimeFilter
{
    All,
    Upcoming,
    Past
}

public sealed record EventWithCount(ScheduleEvent Event, int RegistrationsCount, bool IsRegistered);

/// <summary>
/// Бизнес-логика работы с мероприятиями.
/// </summary>
public interface IEventService
{
    Task<IReadOnlyList<EventWithCount>> GetEventsAsync(EventFilter filter, string? currentUserId, CancellationToken ct = default);
    Task<EventWithCount?> GetEventAsync(int id, string? currentUserId, CancellationToken ct = default);
    Task<ServiceResult<int>> CreateEventAsync(string title, DateTime startsAt, string description, ClaimsPrincipal actor, CancellationToken ct = default);
    Task<ServiceResult> UpdateEventAsync(int id, string title, DateTime startsAt, string description, uint version, ClaimsPrincipal actor, CancellationToken ct = default);
    Task<ServiceResult> DeleteEventAsync(int id, ClaimsPrincipal actor, CancellationToken ct = default);
    Task<ServiceResult> RegisterAsync(int eventId, ClaimsPrincipal actor, CancellationToken ct = default);
    Task<ServiceResult> UnregisterAsync(int eventId, ClaimsPrincipal actor, CancellationToken ct = default);
}
