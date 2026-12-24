using System.Security.Claims;
using LetovoSchedule.Authorization;
using LetovoSchedule.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace LetovoSchedule.Services;

/// <summary>
/// Бизнес-логика мероприятий. Проверки прав (роль администратора и владение
/// записью) выполняются здесь через IAuthorizationService, а не только в UI.
/// Школьные события видит каждый, личные — только владелец.
/// </summary>
public sealed class EventService(
    IDbContextFactory<ApplicationDbContext> dbFactory,
    IAuthorizationService authorization,
    ILogger<EventService> logger) : IEventService
{
    public const int MaxTitleLength = 200;
    public const int MaxDescriptionLength = 4000;

    public async Task<IReadOnlyList<EventWithCount>> GetEventsAsync(EventFilter filter, string? currentUserId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var query = db.Events.AsNoTracking();

        // Права на чтение: школьные события + личные текущего пользователя.
        query = query.Where(e =>
            e.Scope == EventScope.School ||
            (currentUserId != null && e.OwnerUserId == currentUserId));

        if (filter.Scope == EventScopeFilter.SchoolOnly)
        {
            query = query.Where(e => e.Scope == EventScope.School);
        }
        else if (filter.Scope == EventScopeFilter.PersonalOnly)
        {
            query = query.Where(e => e.Scope == EventScope.Personal);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            var pattern = $"%{EscapeLike(term)}%";
            query = query.Where(e =>
                EF.Functions.ILike(e.Title, pattern, "\\") ||
                EF.Functions.ILike(e.Description, pattern, "\\"));
        }

        var now = DateTime.Now;
        query = filter.Time switch
        {
            EventTimeFilter.Upcoming => query.Where(e => e.StartsAt >= now),
            EventTimeFilter.Past => query.Where(e => e.StartsAt < now),
            _ => query
        };

        // Диапазон дат для календарной сетки (месяц). Использует индекс IX_Events_StartsAt.
        if (filter.From is not null)
        {
            var from = filter.From.Value;
            query = query.Where(e => e.StartsAt >= from);
        }

        if (filter.To is not null)
        {
            var to = filter.To.Value;
            query = query.Where(e => e.StartsAt < to);
        }

        // Один SQL-запрос с коррелированными подзапросами — без N+1.
        return await query
            .OrderBy(e => e.StartsAt)
            .ThenBy(e => e.Id)
            .Select(e => new EventWithCount(
                e,
                e.Scope == EventScope.School
                    ? db.EventRegistrations.Count(r => r.EventId == e.Id)
                    : 0,
                e.Scope == EventScope.School && currentUserId != null &&
                    db.EventRegistrations.Any(r => r.EventId == e.Id && r.UserId == currentUserId)))
            .ToListAsync(ct);
    }

    public async Task<EventWithCount?> GetEventAsync(int id, string? currentUserId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.Events.AsNoTracking()
            .Where(e => e.Id == id)
            .Where(e => e.Scope == EventScope.School ||
                        (currentUserId != null && e.OwnerUserId == currentUserId))
            .Select(e => new EventWithCount(
                e,
                e.Scope == EventScope.School
                    ? db.EventRegistrations.Count(r => r.EventId == e.Id)
                    : 0,
                e.Scope == EventScope.School && currentUserId != null &&
                    db.EventRegistrations.Any(r => r.EventId == e.Id && r.UserId == currentUserId)))
            .SingleOrDefaultAsync(ct);
    }

    public Task<ServiceResult<int>> CreateEventAsync(string title, DateTime startsAt, string description, ClaimsPrincipal actor, CancellationToken ct = default) =>
        CreateAsync(title, startsAt, description, EventScope.School, actor, ct);

    public Task<ServiceResult<int>> CreatePersonalEventAsync(string title, DateTime startsAt, string description, ClaimsPrincipal actor, CancellationToken ct = default) =>
        CreateAsync(title, startsAt, description, EventScope.Personal, actor, ct);

    private async Task<ServiceResult<int>> CreateAsync(
        string title, DateTime startsAt, string description, EventScope scope, ClaimsPrincipal actor, CancellationToken ct)
    {
        var actorUserId = actor.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(actorUserId))
        {
            return ServiceResult<int>.Fail("Войдите, чтобы создать мероприятие.");
        }

        if (scope == EventScope.School &&
            !(await authorization.AuthorizeAsync(actor, Policies.AdminOnly)).Succeeded)
        {
            logger.LogWarning("Пользователь {User} без прав администратора пытался создать школьное мероприятие", actor.Identity?.Name);
            return ServiceResult<int>.Fail("Недостаточно прав для добавления общешкольного мероприятия.");
        }

        title = title.Trim();
        description = description.Trim();

        var validation = Validate(title, description, startsAt);
        if (validation is not null)
        {
            return ServiceResult<int>.Fail(validation);
        }

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var entity = new ScheduleEvent
        {
            Title = title,
            StartsAt = startsAt,
            Description = description,
            Scope = scope,
            OwnerUserId = actorUserId
        };

        db.Events.Add(entity);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            logger.LogWarning(ex, "Не удалось создать мероприятие {Title}", title);
            return ServiceResult<int>.Fail(DescribeDbError(ex, scope));
        }

        logger.LogInformation("Создано мероприятие {EventId} ({Scope}) пользователем {UserId}", entity.Id, scope, actorUserId);
        return ServiceResult<int>.Ok(entity.Id);
    }

    public async Task<ServiceResult> UpdateEventAsync(int id, string title, DateTime startsAt, string description, uint version, ClaimsPrincipal actor, CancellationToken ct = default)
    {
        title = title.Trim();
        description = description.Trim();

        var validation = Validate(title, description, startsAt);
        if (validation is not null)
        {
            return ServiceResult.Fail(validation);
        }

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var entity = await db.Events.SingleOrDefaultAsync(e => e.Id == id, ct);
        if (entity is null)
        {
            return ServiceResult.Fail("Мероприятие не найдено.");
        }

        // Школьное событие меняет только администратор, личное — строго его владелец
        // (политика OwnerOnly, без обхода для администратора).
        var allowed = entity.Scope == EventScope.School
            ? (await authorization.AuthorizeAsync(actor, Policies.AdminOnly)).Succeeded
            : (await authorization.AuthorizeAsync(actor, entity, Policies.OwnerOnly)).Succeeded;
        if (!allowed)
        {
            logger.LogWarning("Пользователь {User} пытался изменить чужое мероприятие {EventId}", actor.Identity?.Name, id);
            return ServiceResult.Fail("Недостаточно прав для изменения этого мероприятия.");
        }

        // Оптимистическая блокировка: применяем только если версия не изменилась.
        db.Entry(entity).Property(e => e.Version).OriginalValue = version;

        entity.Title = title;
        entity.StartsAt = startsAt;
        entity.Description = description;

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            logger.LogInformation("Конфликт версий при изменении мероприятия {EventId}", id);
            return ServiceResult.Fail("Мероприятие уже изменено другим пользователем. Обновите страницу.");
        }
        catch (DbUpdateException ex)
        {
            logger.LogWarning(ex, "Не удалось изменить мероприятие {EventId}", id);
            return ServiceResult.Fail(DescribeDbError(ex, entity.Scope));
        }

        logger.LogInformation("Изменено мероприятие {EventId} пользователем {User}", id, actor.Identity?.Name);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteEventAsync(int id, ClaimsPrincipal actor, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var entity = await db.Events.SingleOrDefaultAsync(e => e.Id == id, ct);
        if (entity is null)
        {
            return ServiceResult.Ok();
        }

        var allowed = entity.Scope == EventScope.School
            ? (await authorization.AuthorizeAsync(actor, Policies.AdminOnly)).Succeeded
            : (await authorization.AuthorizeAsync(actor, entity, Policies.OwnerOnly)).Succeeded;
        if (!allowed)
        {
            logger.LogWarning("Пользователь {User} пытался удалить чужое мероприятие {EventId}", actor.Identity?.Name, id);
            return ServiceResult.Fail("Недостаточно прав для удаления этого мероприятия.");
        }

        db.Events.Remove(entity);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Удалено мероприятие {EventId} пользователем {User}", id, actor.Identity?.Name);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> RegisterAsync(int eventId, ClaimsPrincipal actor, CancellationToken ct = default)
    {
        var userId = actor.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return ServiceResult.Fail("Войдите, чтобы записаться на мероприятие.");
        }

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var eventInfo = await db.Events
            .Where(e => e.Id == eventId)
            .Select(e => new { e.Scope, e.OwnerUserId })
            .SingleOrDefaultAsync(ct);
        if (eventInfo is null || (eventInfo.Scope == EventScope.Personal && eventInfo.OwnerUserId != userId))
        {
            return ServiceResult.Fail("Мероприятие не найдено.");
        }

        if (eventInfo.Scope == EventScope.Personal)
        {
            return ServiceResult.Fail("На личные события записываться не нужно — они видны только вам.");
        }

        // Повторная запись идемпотентна; от гонок защищает уникальный индекс.
        if (await db.EventRegistrations.AnyAsync(r => r.EventId == eventId && r.UserId == userId, ct))
        {
            return ServiceResult.Ok();
        }

        db.EventRegistrations.Add(new EventRegistration { EventId = eventId, UserId = userId });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex) || IsForeignKeyViolation(ex))
        {
            // Уникальный индекс сработал при параллельном запросе — запись уже есть.
            // Нарушение внешнего ключа — мероприятие удалили одновременно.
            if (IsForeignKeyViolation(ex))
            {
                return ServiceResult.Fail("Мероприятие не найдено.");
            }

            return ServiceResult.Ok();
        }

        logger.LogInformation("Пользователь {UserId} записался на мероприятие {EventId}", userId, eventId);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> UnregisterAsync(int eventId, ClaimsPrincipal actor, CancellationToken ct = default)
    {
        var userId = actor.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return ServiceResult.Fail("Войдите, чтобы отменить запись.");
        }

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        // Пользователь может отменить только свою запись (userId берётся из claims).
        var registration = await db.EventRegistrations
            .SingleOrDefaultAsync(r => r.EventId == eventId && r.UserId == userId, ct);
        if (registration is null)
        {
            return ServiceResult.Ok();
        }

        db.EventRegistrations.Remove(registration);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Пользователь {UserId} отменил запись на мероприятие {EventId}", userId, eventId);
        return ServiceResult.Ok();
    }

    private static string? Validate(string title, string description, DateTime startsAt)
    {
        if (string.IsNullOrWhiteSpace(title)) return "Укажите название мероприятия.";
        if (title.Length > MaxTitleLength) return $"Название не должно превышать {MaxTitleLength} символов.";
        if (string.IsNullOrWhiteSpace(description)) return "Укажите описание мероприятия.";
        if (description.Length > MaxDescriptionLength) return $"Описание не должно превышать {MaxDescriptionLength} символов.";
        if (startsAt == default) return "Укажите дату и время мероприятия.";
        return null;
    }

    private static bool IsUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };

    private static bool IsForeignKeyViolation(DbUpdateException ex) =>
        ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation };

    private static string DescribeDbError(DbUpdateException ex, EventScope scope) =>
        ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
            ? (scope == EventScope.Personal
                ? "У вас уже есть личное событие с таким названием и датой."
                : "Мероприятие с таким названием и датой уже существует.")
            : "Не удалось сохранить мероприятие. Проверьте введённые данные.";

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
