using Microsoft.AspNetCore.Hosting;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using LetovoSchedule.Data;
using Testcontainers.PostgreSql;
using Xunit;

namespace LetovoSchedule.Tests.Integration;

/// <summary>
/// Поднимает всё приложение целиком (WebApplicationFactory) на отдельной базе
/// в контейнере PostgreSQL и проверяет HTTP-слой: Minimal API, редиректы
/// авторизации, защиту от анонимной записи.
/// </summary>
public sealed class WebAppFixture : IAsyncLifetime
{
    private PostgreSqlContainer? container;

    public WebApplicationFactory<Program> Factory { get; private set; } = default!;

    public async Task InitializeAsync()
    {
        string connectionString;
        var external = Environment.GetEnvironmentVariable("LETOVO_TEST_POSTGRES_WEB");
        if (!string.IsNullOrWhiteSpace(external))
        {
            connectionString = external;
        }
        else
        {
            container = new PostgreSqlBuilder()
                .WithImage("postgres:16-alpine")
                .WithDatabase("letovoschedule_webtests")
                .WithUsername("letovoschedule")
                .WithPassword("letovoschedule")
                .Build();
            (connectionString, var started) = await PostgresFallback.StartAsync(container, "letovoschedule_webtests");
            if (!started)
            {
                container = null;
            }
        }
        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:DefaultConnection", connectionString);
            builder.UseSetting("SeedAdmin:Email", "admin@letovoschedule.local");
            builder.UseSetting("SeedAdmin:Password", "Admin123!");
            builder.UseEnvironment("Development");
        });
        // Прогреваем приложение: применяются миграции и DbSeeder.
        using var client = Factory.CreateClient();
        await client.GetAsync("/");
    }

    public async Task DisposeAsync()
    {
        if (Factory is not null)
        {
            await Factory.DisposeAsync();
        }
        if (container is not null)
        {
            await container.DisposeAsync();
        }
    }
}

public class WebAppFactoryTests : IClassFixture<WebAppFixture>
{
    private readonly WebAppFixture fixture;

    public WebAppFactoryTests(WebAppFixture fixture) => this.fixture = fixture;

    [Fact]
    public async Task HomePage_IsAvailableAnonymously()
    {
        using var client = fixture.Factory.CreateClient();
        var response = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("Расписание мероприятий", html);
    }

    [Fact]
    public async Task Api_GetEvents_ReturnsSeededEventsAsJson()
    {
        using var client = fixture.Factory.CreateClient();
        var response = await client.GetAsync("/api/events/");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(doc.RootElement.GetArrayLength() >= 3);
    }

    [Fact]
    public async Task Api_SearchAndFilter_Works()
    {
        using var client = fixture.Factory.CreateClient();
        var response = await client.GetAsync("/api/events/?search=концерт&time=upcoming");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var items = doc.RootElement.EnumerateArray().ToList();
        Assert.Single(items);
        Assert.Contains("концерт", items[0].GetProperty("title").GetString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Api_CreateEvent_WithoutLogin_IsUnauthorized()
    {
        using var client = fixture.Factory.CreateClient();
        var content = new StringContent(
            JsonSerializer.Serialize(new { title = "Анонимное", description = "Описание", startsAt = "2027-03-01T10:00:00" }),
            Encoding.UTF8, "application/json");

        var response = await client.PostAsync("/api/events/", content);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Api_CreateEvent_AsAdmin_Succeeds_AndDuplicateReturnsBadRequest()
    {
        using var client = fixture.Factory.CreateClient();

        // Заходим как администратор: получаем antiforgery-токен со страницы логина
        // и отправляем форму логина так же, как это делает браузер.
        var (email, password) = await GetSeededAdminAsync();
        var loginPage = await client.GetStringAsync("/Account/Login");
        var token = ExtractAntiforgeryToken(loginPage);

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Email"] = email,
            ["Input.Password"] = password,
            ["Input.RememberMe"] = "false",
            ["_handler"] = "login",
            ["__RequestVerificationToken"] = token
        });
        var loginResponse = await client.PostAsync("/Account/Login", form);
        Assert.True(loginResponse.IsSuccessStatusCode || loginResponse.StatusCode == HttpStatusCode.Redirect,
            $"Логин не удался: {(int)loginResponse.StatusCode} {loginResponse.StatusCode}");

        var payload = new { title = $"API-{Guid.NewGuid():N}", description = "Создано через API", startsAt = "2027-03-01T10:00:00" };
        var first = await client.PostAsJsonAsync("/api/events/", payload);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await client.PostAsJsonAsync("/api/events/", payload);
        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
        var error = await second.Content.ReadAsStringAsync();
        Assert.Contains("уже существует", error);
    }

    [Fact]
    public async Task AddEventPage_Anonymously_IsNotAvailable()
    {
        using var client = fixture.Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var response = await client.GetAsync("/events/add");
        Assert.True(
            response.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.Unauthorized or HttpStatusCode.Found,
            $"Неожиданный статус: {response.StatusCode}");
    }

    private async Task<(string Email, string Password)> GetSeededAdminAsync()
    {
        using var scope = fixture.Factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = await userManager.FindByEmailAsync("admin@letovoschedule.local");
        Assert.NotNull(admin);
        Assert.True(await userManager.IsInRoleAsync(admin, DbSeeder.AdminRole));
        return ("admin@letovoschedule.local", "Admin123!");
    }

    private static string ExtractAntiforgeryToken(string html)
    {
        var marker = "name=\"__RequestVerificationToken\"";
        var start = html.IndexOf(marker, StringComparison.Ordinal);
        Assert.True(start >= 0, "На странице нет antiforgery-токена");
        var valueStart = html.IndexOf("value=\"", start, StringComparison.Ordinal) + "value=\"".Length;
        var valueEnd = html.IndexOf('"', valueStart);
        return html[valueStart..valueEnd];
    }
}
