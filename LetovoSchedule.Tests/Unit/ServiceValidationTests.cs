using LetovoSchedule.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace LetovoSchedule.Tests.Unit;

public class ServiceValidationTests
{
    private static EventService CreateEventService() =>
        new(new TestHelpers.ThrowingDbContextFactory(), TestHelpers.BuildAuthorizationService(), NullLogger<EventService>.Instance);

    private static FeedbackService CreateFeedbackService() =>
        new(new TestHelpers.ThrowingDbContextFactory(), TestHelpers.BuildAuthorizationService(), NullLogger<FeedbackService>.Instance);

    [Theory]
    [InlineData("", "Описание", "2027-01-01")]
    [InlineData("   ", "Описание", "2027-01-01")]
    [InlineData("Название", "", "2027-01-01")]
    [InlineData("Название", "   ", "2027-01-01")]
    public async Task CreateEvent_RejectsEmptyTitleOrDescription(string title, string description, string date)
    {
        var result = await CreateEventService().CreateEventAsync(
            title, DateTime.Parse(date), description, TestHelpers.Admin());

        Assert.False(result.Succeeded);
        Assert.False(string.IsNullOrWhiteSpace(result.Error));
    }

    [Fact]
    public async Task CreateEvent_RejectsTooLongTitle()
    {
        var result = await CreateEventService().CreateEventAsync(
            new string('a', 201), new DateTime(2027, 1, 1), "Описание", TestHelpers.Admin());

        Assert.False(result.Succeeded);
        Assert.Contains("200", result.Error);
    }

    [Fact]
    public async Task CreateEvent_RejectsTooLongDescription()
    {
        var result = await CreateEventService().CreateEventAsync(
            "Название", new DateTime(2027, 1, 1), new string('a', 4001), TestHelpers.Admin());

        Assert.False(result.Succeeded);
        Assert.Contains("4000", result.Error);
    }

    [Fact]
    public async Task CreateEvent_RejectsDefaultDate()
    {
        var result = await CreateEventService().CreateEventAsync(
            "Название", default, "Описание", TestHelpers.Admin());

        Assert.False(result.Succeeded);
        Assert.Contains("дату", result.Error);
    }

    [Fact]
    public async Task CreateEvent_DeniesNonAdmin_BeforeTouchingDatabase()
    {
        var result = await CreateEventService().CreateEventAsync(
            "Название", new DateTime(2027, 1, 1), "Описание", TestHelpers.User());

        Assert.False(result.Succeeded);
        Assert.Contains("прав", result.Error);
    }

    [Fact]
    public async Task UpdateEvent_ValidatesInput_BeforeLoadingEntity()
    {
        var result = await CreateEventService().UpdateEventAsync(
            1, " ", new DateTime(2027, 1, 1), "Описание", 1, TestHelpers.Admin());

        Assert.False(result.Succeeded);
        Assert.NotNull(result.Error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateFeedback_RejectsEmptyMessage(string message)
    {
        var result = await CreateFeedbackService().CreateAsync(message, null, null);

        Assert.False(result.Succeeded);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public async Task CreateFeedback_RejectsTooLongMessageAndContact()
    {
        var service = CreateFeedbackService();

        var longMessage = await service.CreateAsync(new string('м', 2001), null, null);
        var longContact = await service.CreateAsync("Сообщение", new string('к', 201), null);

        Assert.False(longMessage.Succeeded);
        Assert.False(longContact.Succeeded);
    }

    [Fact]
    public async Task GetForUser_ReturnsEmpty_ForAnonymous()
    {
        var feedback = await CreateFeedbackService().GetForUserAsync(TestHelpers.Principal(null));

        Assert.Empty(feedback);
    }
}
