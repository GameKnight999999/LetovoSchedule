using LetovoSchedule.Data;
using LetovoSchedule.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace LetovoSchedule.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class EventServiceIntegrationTests(PostgresFixture fixture)
{
    private EventService CreateService()
    {
        var factory = fixture.CreateFactory();
        return new EventService(factory, TestHelpers.BuildAuthorizationService(), NullLogger<EventService>.Instance);
    }

    private async Task EnsureUsersAsync(params string[] userIds)
    {
        await using var db = await fixture.CreateFactory().CreateDbContextAsync();
        foreach (var id in userIds)
        {
            if (!await db.Users.AnyAsync(u => u.Id == id))
            {
                db.Users.Add(new ApplicationUser
                {
                    Id = id,
                    UserName = $"{id}@test.local",
                    NormalizedUserName = $"{id}@TEST.LOCAL".ToUpperInvariant(),
                    Email = $"{id}@test.local",
                    NormalizedEmail = $"{id}@TEST.LOCAL".ToUpperInvariant(),
                    EmailConfirmed = true,
                    SecurityStamp = Guid.NewGuid().ToString()
                });
            }
        }

        await db.SaveChangesAsync();
    }

    private static string UniqueTitle(string prefix) => $"{prefix}-{Guid.NewGuid():N}";

    // Даты для изменяемых тестовых сценариев тоже делаем уникальными, иначе
    // при повторных прогонах на одной и той же тестовой БД срабатывает
    // частичный уникальный индекс (Title, StartsAt) для школьных событий.
    private static DateTime UniqueDate() =>
        new DateTime(2030, 1, 1).AddMinutes(Random.Shared.Next(1, 3_000_000));

    [Fact]
    public async Task Create_ThenFilterAndSearch_FindsEvent()
    {
        await EnsureUsersAsync("admin");
        var service = CreateService();
        var title = UniqueTitle("Поиск");
        var created = await service.CreateEventAsync(title, new DateTime(2030, 5, 1, 12, 0, 0), "Описание для поиска", TestHelpers.Admin("admin"));
        Assert.True(created.Succeeded, created.Error);

        var found = await service.GetEventsAsync(new EventFilter(title[..20]), "admin");
        Assert.Contains(found, e => e.Event.Id == created.Value);
        Assert.Equal("Описание для поиска", found.Single(e => e.Event.Id == created.Value).Event.Description);

        var upcoming = await service.GetEventsAsync(new EventFilter(title[..20], EventTimeFilter.Upcoming), "admin");
        Assert.Contains(upcoming, e => e.Event.Id == created.Value);

        var past = await service.GetEventsAsync(new EventFilter(title[..20], EventTimeFilter.Past), "admin");
        Assert.DoesNotContain(past, e => e.Event.Id == created.Value);
    }

    [Fact]
    public async Task Create_DuplicateTitleAndDate_ReturnsFriendlyError()
    {
        await EnsureUsersAsync("admin");
        var service = CreateService();
        var title = UniqueTitle("Дубль");
        var date = new DateTime(2030, 6, 1, 10, 0, 0);

        var first = await service.CreateEventAsync(title, date, "Первое", TestHelpers.Admin("admin"));
        var second = await service.CreateEventAsync(title, date, "Второе", TestHelpers.Admin("admin"));

        Assert.True(first.Succeeded);
        Assert.False(second.Succeeded);
        Assert.Contains("уже существует", second.Error);
    }

    [Fact]
    public async Task Update_StaleVersion_ReturnsConflict()
    {
        await EnsureUsersAsync("admin");
        var service = CreateService();
        var created = await service.CreateEventAsync(UniqueTitle("Версия"), UniqueDate(), "Описание", TestHelpers.Admin("admin"));
        Assert.True(created.Succeeded);

        var initial = (await service.GetEventAsync(created.Value, "admin"))!;
        var updated = await service.UpdateEventAsync(created.Value, UniqueTitle("Обновлено"), initial.Event.StartsAt, "Новое описание", initial.Event.Version, TestHelpers.Admin("admin"));
        Assert.True(updated.Succeeded, updated.Error);

        // Вторая попытка с той же (устаревшей) версией должна вернуть понятную ошибку.
        var stale = await service.UpdateEventAsync(created.Value, UniqueTitle("Ещё"), initial.Event.StartsAt, "Ещё описание", initial.Event.Version, TestHelpers.Admin("admin"));
        Assert.False(stale.Succeeded);
        Assert.Contains("изменено", stale.Error);
    }

    [Fact]
    public async Task SchoolEvent_CanOnlyBeEditedByAdmin_PersonalOnlyByOwner()
    {
        await EnsureUsersAsync("admin", "owner", "stranger");
        var service = CreateService();

        // Пользователь не может создать школьное событие.
        var schoolAttempt = await service.CreateEventAsync(UniqueTitle("Чужое школьное"), new DateTime(2030, 8, 1, 10, 0, 0), "Описание", TestHelpers.User("owner"));
        Assert.False(schoolAttempt.Succeeded);

        // Школьное событие создаёт администратор и никто, кроме администратора, не меняет.
        var school = await service.CreateEventAsync(UniqueTitle("Школьное"), UniqueDate(), "Описание", TestHelpers.Admin("admin"));
        Assert.True(school.Succeeded);
        var schoolItem = (await service.GetEventAsync(school.Value, "owner"))!;
        var byOwner = await service.UpdateEventAsync(school.Value, UniqueTitle("Чужое"), schoolItem.Event.StartsAt, "Описание", schoolItem.Event.Version, TestHelpers.User("owner"));
        Assert.False(byOwner.Succeeded);
        Assert.Contains("прав", byOwner.Error);
        var byAdmin = await service.UpdateEventAsync(school.Value, UniqueTitle("Школьное 2"), schoolItem.Event.StartsAt, "Описание", schoolItem.Event.Version, TestHelpers.Admin("admin"));
        Assert.True(byAdmin.Succeeded, byAdmin.Error);

        // Личное событие создаёт пользователь, его не видит и не меняет другой пользователь.
        var personal = await service.CreatePersonalEventAsync(UniqueTitle("Личное"), UniqueDate(), "Описание", TestHelpers.User("owner"));
        Assert.True(personal.Succeeded);

        Assert.NotNull(await service.GetEventAsync(personal.Value, "owner"));

        // Для чужого и для анонима личное событие не существует (нет IDOR на чтении).
        Assert.Null(await service.GetEventAsync(personal.Value, "stranger"));
        Assert.Null(await service.GetEventAsync(personal.Value, null));
        Assert.DoesNotContain(await service.GetEventsAsync(new EventFilter(), "stranger"), e => e.Event.Id == personal.Value);
        Assert.DoesNotContain(await service.GetEventsAsync(new EventFilter(), null), e => e.Event.Id == personal.Value);
        Assert.Contains(await service.GetEventsAsync(new EventFilter(), "owner"), e => e.Event.Id == personal.Value);

        var personalItem = (await service.GetEventAsync(personal.Value, "owner"))!;
        var personalByStranger = await service.UpdateEventAsync(personal.Value, UniqueTitle("Чужое"), personalItem.Event.StartsAt, "Описание", personalItem.Event.Version, TestHelpers.User("stranger"));
        Assert.False(personalByStranger.Succeeded);
        Assert.Contains("прав", personalByStranger.Error);

        var personalByOwner = await service.UpdateEventAsync(personal.Value, UniqueTitle("Своё"), personalItem.Event.StartsAt, "Описание", personalItem.Event.Version, TestHelpers.User("owner"));
        Assert.True(personalByOwner.Succeeded, personalByOwner.Error);

        // Даже администратор не видит и не меняет чужое личное событие.
        Assert.Null(await service.GetEventAsync(personal.Value, "admin"));
        var personalByAdmin = await service.UpdateEventAsync(personal.Value, UniqueTitle("Чужое"), personalItem.Event.StartsAt, "Описание", personalItem.Event.Version, TestHelpers.Admin("admin"));
        Assert.False(personalByAdmin.Succeeded);
        Assert.Contains("прав", personalByAdmin.Error);
        Assert.False((await service.DeleteEventAsync(personal.Value, TestHelpers.Admin("admin"))).Succeeded);

        // На личное событие нельзя записаться.
        var registerPersonal = await service.RegisterAsync(personal.Value, TestHelpers.User("owner"));
        Assert.False(registerPersonal.Succeeded);
    }

    [Fact]
    public async Task Register_IsIdempotent_AndSurvivesConcurrentRequests()
    {
        await EnsureUsersAsync("admin", "racer1");
        var service = CreateService();
        var created = await service.CreateEventAsync(UniqueTitle("Запись"), new DateTime(2030, 9, 1, 10, 0, 0), "Описание", TestHelpers.Admin("admin"));
        Assert.True(created.Succeeded);

        var tasks = Enumerable.Range(0, 8)
            .Select(_ => service.RegisterAsync(created.Value, TestHelpers.User("racer1")))
            .ToArray();
        var results = await Task.WhenAll(tasks);

        Assert.All(results, r => Assert.True(r.Succeeded, r.Error));

        await using var db = await fixture.CreateFactory().CreateDbContextAsync();
        var count = await db.EventRegistrations.CountAsync(r => r.EventId == created.Value && r.UserId == "racer1");
        Assert.Equal(1, count);

        var withCount = (await service.GetEventAsync(created.Value, "racer1"))!;
        Assert.Equal(1, withCount.RegistrationsCount);
        Assert.True(withCount.IsRegistered);

        Assert.True((await service.UnregisterAsync(created.Value, TestHelpers.User("racer1"))).Succeeded);
        Assert.False((await service.GetEventAsync(created.Value, "racer1"))!.IsRegistered);
    }

    [Fact]
    public async Task DatabaseConstraints_RejectBlankTitle_EvenIfServiceBypassed()
    {
        await EnsureUsersAsync("admin");
        await using var db = await fixture.CreateFactory().CreateDbContextAsync();
        db.Events.Add(new ScheduleEvent
        {
            Title = "   ",
            Description = "Описание",
            StartsAt = new DateTime(2030, 10, 1, 10, 0, 0),
            OwnerUserId = "admin", Scope = EventScope.School
        });

        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Contains("CK_Events_Title_NotEmpty", ex.InnerException?.Message);
    }
}
