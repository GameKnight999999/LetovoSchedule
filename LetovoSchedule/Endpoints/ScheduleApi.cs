using System.Security.Claims;
using LetovoSchedule.Authorization;
using LetovoSchedule.Data;
using LetovoSchedule.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LetovoSchedule.Endpoints;

/// <summary>
/// Minimal API поверх сервисов: JSON-доступ к расписанию.
/// Чтение публичное (личные события видны только владельцу после входа),
/// запись — в соответствии с правами, все проверки прав — в сервисах.
/// Полное описание события хранится в Markdown, API отдаёт и исходный Markdown,
/// и отрендеренный HTML (без сырого HTML — защита от XSS).
/// </summary>
public static class ScheduleApi
{
    public sealed record CreateEventRequest(DateTime StartsAt, string Title, string Description, bool Personal = false);
    public sealed record CreateFeedbackRequest(string Message, string? Contact);

    public static IEndpointRouteBuilder MapScheduleApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/events");

        api.MapGet("/", async (string? search, string? time, string? scope, DateTime? from, DateTime? to, IEventService events, IMarkdownRenderer markdown, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var filter = new EventFilter(search, ParseTime(time), ParseScope(scope), from, to);
            var list = await events.GetEventsAsync(filter, user.FindFirstValue(ClaimTypes.NameIdentifier), ct);
            return Results.Ok(list.Select(x => ToDto(x, markdown)));
        });

        api.MapGet("/{id:int}", async (int id, IEventService events, IMarkdownRenderer markdown, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var found = await events.GetEventAsync(id, user.FindFirstValue(ClaimTypes.NameIdentifier), ct);
            return found is null
                ? Results.NotFound(new { error = "Мероприятие не найдено." })
                : Results.Ok(ToDto(found, markdown));
        });

        api.MapPost("/", async (CreateEventRequest request, IEventService events, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var result = request.Personal
                ? await events.CreatePersonalEventAsync(request.Title, request.StartsAt, request.Description, user, ct)
                : await events.CreateEventAsync(request.Title, request.StartsAt, request.Description, user, ct);
            return result.Succeeded
                ? Results.Created($"/api/events/{result.Value}", new { id = result.Value })
                : Results.BadRequest(new { error = result.Error });
        }).RequireAuthorization();

        api.MapPut("/{id:int}", async (int id, CreateEventRequest request, uint? version, IEventService events, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var result = await events.UpdateEventAsync(id, request.Title, request.StartsAt, request.Description, version ?? 0, user, ct);
            return result.Succeeded ? Results.NoContent() : Results.BadRequest(new { error = result.Error });
        }).RequireAuthorization();

        api.MapDelete("/{id:int}", async (int id, IEventService events, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var result = await events.DeleteEventAsync(id, user, ct);
            return result.Succeeded ? Results.NoContent() : Results.BadRequest(new { error = result.Error });
        }).RequireAuthorization();

        api.MapPost("/{id:int}/registrations", async (int id, IEventService events, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var result = await events.RegisterAsync(id, user, ct);
            return result.Succeeded ? Results.NoContent() : Results.BadRequest(new { error = result.Error });
        }).RequireAuthorization();

        api.MapDelete("/{id:int}/registrations", async (int id, IEventService events, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var result = await events.UnregisterAsync(id, user, ct);
            return result.Succeeded ? Results.NoContent() : Results.BadRequest(new { error = result.Error });
        }).RequireAuthorization();

        var feedbackApi = app.MapGroup("/api/feedback");

        feedbackApi.MapPost("/", async (CreateFeedbackRequest request, IFeedbackService feedback, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var result = await feedback.CreateAsync(request.Message, request.Contact, user.FindFirstValue(ClaimTypes.NameIdentifier), ct);
            return result.Succeeded
                ? Results.Created($"/api/feedback/{result.Value}", new { id = result.Value })
                : Results.BadRequest(new { error = result.Error });
        });

        feedbackApi.MapGet("/my", async (IFeedbackService feedback, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var list = await feedback.GetForUserAsync(user, ct);
            return Results.Ok(list.Select(f => new { f.Id, f.Message, f.Contact, f.CreatedAt }));
        }).RequireAuthorization();

        feedbackApi.MapDelete("/{id:int}", async (int id, IFeedbackService feedback, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var result = await feedback.DeleteAsync(id, user, ct);
            return result.Succeeded ? Results.NoContent() : Results.BadRequest(new { error = result.Error });
        }).RequireAuthorization();

        return app;
    }

    private static object ToDto(EventWithCount x, IMarkdownRenderer markdown) => new
    {
        x.Event.Id,
        x.Event.StartsAt,
        x.Event.Title,
        x.Event.Description,
        DescriptionHtml = markdown.ToHtml(x.Event.Description),
        Scope = x.Event.Scope == EventScope.Personal ? "personal" : "school",
        x.RegistrationsCount,
        x.IsRegistered
    };

    private static EventTimeFilter ParseTime(string? time) => time?.ToLowerInvariant() switch
    {
        "upcoming" => EventTimeFilter.Upcoming,
        "past" => EventTimeFilter.Past,
        _ => EventTimeFilter.All
    };

    private static EventScopeFilter ParseScope(string? scope) => scope?.ToLowerInvariant() switch
    {
        "school" => EventScopeFilter.SchoolOnly,
        "personal" => EventScopeFilter.PersonalOnly,
        _ => EventScopeFilter.All
    };
}
