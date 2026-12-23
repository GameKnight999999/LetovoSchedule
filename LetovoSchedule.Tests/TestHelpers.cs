using System.Security.Claims;
using LetovoSchedule.Authorization;
using LetovoSchedule.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Identity;

namespace LetovoSchedule.Tests;

internal static class TestHelpers
{
    public static ClaimsPrincipal Principal(string? userId, params string[] roles)
    {
        var claims = new List<Claim>();
        if (userId is not null)
        {
            claims.Add(new Claim(ClaimTypes.NameIdentifier, userId));
            claims.Add(new Claim(ClaimTypes.Name, $"{userId}@test.local"));
        }

        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
        var identity = new ClaimsIdentity(claims, userId is null ? null : "Test");
        return new ClaimsPrincipal(identity);
    }

    public static ClaimsPrincipal Admin(string userId = "admin") => Principal(userId, DbSeeder.AdminRole);

    public static ClaimsPrincipal User(string userId = "user") => Principal(userId);

    public static IAuthorizationService BuildAuthorizationService()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization(options =>
        {
            options.AddPolicy(Policies.AdminOnly, p => p.RequireRole(DbSeeder.AdminRole));
            options.AddPolicy(Policies.OwnerOrAdmin, p => p.AddRequirements(new OwnerOrAdminRequirement()));
            options.AddPolicy(Policies.OwnerOnly, p => p.AddRequirements(new OwnerOnlyRequirement()));
        });
        services.AddSingleton<IAuthorizationHandler, OwnerOrAdminHandler>();
        services.AddSingleton<IAuthorizationHandler, OwnerOnlyHandler>();
        return services.BuildServiceProvider().GetRequiredService<IAuthorizationService>();
    }

    /// <summary>
    /// Опции подключения к PostgreSQL для тестов. Identity-модель зависит от
    /// IdentityOptions.Stores.SchemaVersion, поэтому передаём провайдер сервисов
    /// с той же схемой v3, что и в Program.cs, — иначе тестовый контекст строит
    /// модель v1 и EF ругается PendingModelChangesWarning.
    /// </summary>
    public static DbContextOptions<ApplicationDbContext> DbOptions(string connectionString)
    {
        var services = new ServiceCollection();
        services.Configure<IdentityOptions>(o => o.Stores.SchemaVersion = IdentitySchemaVersions.Version3);
        var provider = services.BuildServiceProvider();
        return new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(connectionString)
            .UseApplicationServiceProvider(provider)
            .Options;
    }

    /// <summary>
    /// Фабрика, которая падает при попытке обратиться к БД: используется в unit-тестах
    /// для проверки, что валидация и проверка прав выполняются до запросов в БД.
    /// </summary>
    public sealed class ThrowingDbContextFactory : IDbContextFactory<ApplicationDbContext>
    {
        public ApplicationDbContext CreateDbContext() =>
            throw new InvalidOperationException("Unit-тест не должен обращаться к базе данных.");
    }
}
