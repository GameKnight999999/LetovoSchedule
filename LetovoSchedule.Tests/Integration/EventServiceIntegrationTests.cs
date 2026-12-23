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
        var created = await service.CreateEventAsync(UniqueTitle("Версия"), new DateTime(2030, 7, 1, 10, 0, 0), "Описание", TestHelpers.Admin("admin"));
        Assert.True(created.Succeeded);

        var initial = (await service.GetEventAsync(created.Value, "admin"))!;
        var updated = await service.UpdateEventAsync(created.Value, "Новое название", initial.Event.StartsAt, "Новое описание", initial.Event.Version, TestHelpers.Admin("admin"));
        Assert.True(updated.Succeeded, updated.Error);

        // Вторая попытка с той же (устаревшей) версией должна вернуть понятную ошибку.
        var stale = await service.UpdateEventAsync(created.Value, "Ещё название", initial.Event.StartsAt, "Ещё описание", initial.Event.Version, TestHelpers.Admin("admin"));
        Assert.False(stale.Succeeded);
        Assert.Contains("изменено", stale.Error);
    }

    [Fact]
    public async Task Update_ByNonOwner_IsDenied()
    {
        await EnsureUsersAsync("admin", "owner", "stranger");
        var service = CreateService();
        var created = await service.CreateEventAsync(UniqueTitle("Владение"), new DateTime(2030, 8, 1, 10, 0, 0), "Описание", TestHelpers.Admin("admin"));
        Assert.True(created.Succeeded);

        var current = (await service.GetEventAsync(created.Value, "owner"))!;

        var byStranger = await service.UpdateEventAsync(created.Value, "Чужое", current.Event.StartsAt, "Описание", current.Event.Version, TestHelpers.User("stranger"));
        Assert.False(byStranger.Succeeded);
        Assert.Contains("прав", byStranger.Error);

        var byOwner = await service.UpdateEventAsync(created.Value, "Своё", current.Event.StartsAt, "Описание", current.Event.Version, TestHelpers.User("owner"));
        Assert.True(byOwner.Succeeded, byOwner.Error);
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
            CreatedByUserId = "admin"
        });

        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Contains("CK_Events_Title_NotEmpty", ex.InnerException?.Message);
    }
}
