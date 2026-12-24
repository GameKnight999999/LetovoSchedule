using Bunit;
using LetovoSchedule.Components.Pages;
using LetovoSchedule.Data;
using LetovoSchedule.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LetovoSchedule.Tests.Components;

public class HomePageTests : BunitContext
{
    private sealed class FakeEventService(IReadOnlyList<EventWithCount> items) : IEventService
    {
        public EventFilter? LastFilter { get; private set; }

        public Task<IReadOnlyList<EventWithCount>> GetEventsAsync(EventFilter filter, string? currentUserId, CancellationToken ct = default)
        {
            LastFilter = filter;
            return Task.FromResult(items);
        }

        public Task<EventWithCount?> GetEventAsync(int id, string? currentUserId, CancellationToken ct = default) =>
            Task.FromResult(items.FirstOrDefault(x => x.Event.Id == id));

        public Task<ServiceResult<int>> CreateEventAsync(string title, DateTime startsAt, string description, System.Security.Claims.ClaimsPrincipal actor, CancellationToken ct = default) =>
            Task.FromResult(ServiceResult<int>.Ok(1));

        public Task<ServiceResult<int>> CreatePersonalEventAsync(string title, DateTime startsAt, string description, System.Security.Claims.ClaimsPrincipal actor, CancellationToken ct = default) =>
            Task.FromResult(ServiceResult<int>.Ok(1));

        public Task<ServiceResult> UpdateEventAsync(int id, string title, DateTime startsAt, string description, uint version, System.Security.Claims.ClaimsPrincipal actor, CancellationToken ct = default) =>
            Task.FromResult(ServiceResult.Ok());

        public Task<ServiceResult> DeleteEventAsync(int id, System.Security.Claims.ClaimsPrincipal actor, CancellationToken ct = default) =>
            Task.FromResult(ServiceResult.Ok());

        public Task<ServiceResult> RegisterAsync(int eventId, System.Security.Claims.ClaimsPrincipal actor, CancellationToken ct = default) =>
            Task.FromResult(ServiceResult.Ok());

        public Task<ServiceResult> UnregisterAsync(int eventId, System.Security.Claims.ClaimsPrincipal actor, CancellationToken ct = default) =>
            Task.FromResult(ServiceResult.Ok());
    }

    // Календарь по умолчанию показывает текущий месяц, поэтому тестовые события
    // нужно ставить на даты текущего месяца, иначе их не будет видно в сетке.
    private static readonly DateTime CurrentMonthDate =
        new(DateTime.Today.Year, DateTime.Today.Month, Math.Min(10, DateTime.DaysInMonth(DateTime.Today.Year, DateTime.Today.Month)), 12, 0, 0);

    private static EventWithCount Item(int id, string title, string markdown, EventScope scope = EventScope.School) =>
        new(new ScheduleEvent
        {
            Id = id,
            Title = title,
            Description = markdown,
            StartsAt = CurrentMonthDate,
            Scope = scope,
            OwnerUserId = "admin"
        }, 2, false);

    private void RegisterServices(IReadOnlyList<EventWithCount> items, System.Security.Claims.ClaimsPrincipal? user = null)
    {
        var principal = user ?? new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity());
        Services.AddSingleton<IEventService>(new FakeEventService(items));
        Services.AddSingleton<IMarkdownRenderer>(new MarkdownRenderer());
        Services.AddSingleton<AuthenticationStateProvider>(new FakeAuthStateProvider(principal));
    }

    private sealed class FakeAuthStateProvider(System.Security.Claims.ClaimsPrincipal user) : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(new AuthenticationState(user));
    }

    [Fact]
    public void RendersEvents_WithPlainTextPreview_WithoutRawMarkdown()
    {
        RegisterServices([Item(1, "Концерт", "**Важно**: начало в 18:00")]);

        var cut = Render<Home>();

        // По умолчанию открыт календарь (сетка месяца); для проверки описания
        // переключаемся на список, где показывается текстовый предпросмотр.
        cut.WaitForAssertion(() => Assert.Contains("Календарь", cut.Markup));
        cut.FindAll("button").First(b => b.TextContent.Contains("Список")).Click();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Концерт", cut.Markup);
            Assert.Contains("Важно: начало в 18:00", cut.Markup);
            Assert.DoesNotContain("**Важно**", cut.Markup);
        });
    }

    [Fact]
    public void Anonymous_DoesNotSeeCreateOrRegisterButtons_AndDoesNotSeePersonalEvent()
    {
        // Сервис отдаёт только то, что разрешено пользователю; аноним не должен видеть кнопок.
        RegisterServices([Item(1, "Школьное", "Описание")]);

        var cut = Render<Home>();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Школьное", cut.Markup);
            Assert.DoesNotContain("Добавить личное событие", cut.Markup);
            Assert.DoesNotContain("Добавить общешкольное", cut.Markup);
            Assert.DoesNotContain("Записаться", cut.Markup);
        });
    }

    [Fact]
    public void PersonalEvent_ShowsPersonalBadge_AndEditLinkForAuthenticatedUser()
    {
        var user = TestHelpers.User("u1");
        var personal = new EventWithCount(new ScheduleEvent
        {
            Id = 5,
            Title = "Моя подготовка",
            Description = "## План\n\n- пункт",
            StartsAt = CurrentMonthDate.AddDays(1),
            Scope = EventScope.Personal,
            OwnerUserId = "u1"
        }, 0, false);
        RegisterServices([personal], user);

        var cut = Render<Home>();

        cut.WaitForAssertion(() => Assert.Contains("Календарь", cut.Markup));
        cut.FindAll("button").First(b => b.TextContent.Contains("Список")).Click();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Моя подготовка", cut.Markup);
            Assert.Contains("Личное", cut.Markup);
            Assert.Contains("events/5/edit", cut.Markup);
            Assert.Contains("Добавить личное событие", cut.Markup);
            Assert.DoesNotContain("Записаться", cut.Markup);
        });
    }

    [Fact]
    public void ErrorFromService_IsShownToUser_InsteadOfCrash()
    {
        var throwing = new ThrowingEventService();
        Services.AddSingleton<IEventService>(throwing);
        Services.AddSingleton<IMarkdownRenderer>(new MarkdownRenderer());
        Services.AddSingleton<AuthenticationStateProvider>(new FakeAuthStateProvider(TestHelpers.User("u1")));

        var cut = Render<Home>();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Не удалось загрузить расписание", cut.Markup);
        });
    }

    private sealed class ThrowingEventService : IEventService
    {
        public Task<IReadOnlyList<EventWithCount>> GetEventsAsync(EventFilter filter, string? currentUserId, CancellationToken ct = default) =>
            throw new InvalidOperationException("database is down");

        public Task<EventWithCount?> GetEventAsync(int id, string? currentUserId, CancellationToken ct = default) => throw new InvalidOperationException();
        public Task<ServiceResult<int>> CreateEventAsync(string title, DateTime startsAt, string description, System.Security.Claims.ClaimsPrincipal actor, CancellationToken ct = default) => throw new InvalidOperationException();
        public Task<ServiceResult<int>> CreatePersonalEventAsync(string title, DateTime startsAt, string description, System.Security.Claims.ClaimsPrincipal actor, CancellationToken ct = default) => throw new InvalidOperationException();
        public Task<ServiceResult> UpdateEventAsync(int id, string title, DateTime startsAt, string description, uint version, System.Security.Claims.ClaimsPrincipal actor, CancellationToken ct = default) => throw new InvalidOperationException();
        public Task<ServiceResult> DeleteEventAsync(int id, System.Security.Claims.ClaimsPrincipal actor, CancellationToken ct = default) => throw new InvalidOperationException();
        public Task<ServiceResult> RegisterAsync(int eventId, System.Security.Claims.ClaimsPrincipal actor, CancellationToken ct = default) => throw new InvalidOperationException();
        public Task<ServiceResult> UnregisterAsync(int eventId, System.Security.Claims.ClaimsPrincipal actor, CancellationToken ct = default) => throw new InvalidOperationException();
    }
}
