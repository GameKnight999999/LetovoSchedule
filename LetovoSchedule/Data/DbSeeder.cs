using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LetovoSchedule.Data;

/// <summary>
/// Применяет миграции, создаёт роли и начальные данные (DbSeeder).
/// </summary>
public static class DbSeeder
{
    public const string AdminRole = "Admin";
    public const string UserRole = "User";

    private const string DefaultAdminEmail = "admin@letovoschedule.local";
    private const string DefaultAdminPassword = "Admin123!";

    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DbSeeder));
        var config = provider.GetRequiredService<IConfiguration>();

        var db = provider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();

        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { AdminRole, UserRole })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var adminEmail = config["SeedAdmin:Email"] ?? DefaultAdminEmail;
        var adminPassword = config["SeedAdmin:Password"] ?? DefaultAdminPassword;

        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(admin, adminPassword);
            if (!result.Succeeded)
            {
                logger.LogError("Не удалось создать администратора: {Errors}",
                    string.Join("; ", result.Errors.Select(e => e.Description)));
                return;
            }

            await userManager.AddToRoleAsync(admin, AdminRole);
            logger.LogInformation("Создан администратор {Email} с ролью {Role}", adminEmail, AdminRole);
        }

        var adminId = await userManager.GetUserIdAsync(admin);
        if (!await db.Events.AnyAsync())
        {
            db.Events.AddRange(
                new ScheduleEvent
                {
                    StartsAt = new DateTime(2026, 12, 20, 10, 0, 0),
                    Title = "Открытый день",
                    Description = "День открытых дверей для родителей и будущих учеников школы Летово.\n\n- экскурсии по кампусу;\n- встречи с преподавателями;\n- ответы на вопросы о поступлении.",
                    OwnerUserId = adminId, Scope = EventScope.School
                },
                new ScheduleEvent
                {
                    StartsAt = new DateTime(2026, 12, 25, 18, 0, 0),
                    Title = "Новогодний концерт",
                    Description = "Праздничный концерт с участием учеников и учителей.\n\n**Начало в 18:00** в актовом зале. Приходите за 15 минут до начала.",
                    OwnerUserId = adminId, Scope = EventScope.School
                },
                new ScheduleEvent
                {
                    StartsAt = new DateTime(2027, 1, 15, 15, 30, 0),
                    Title = "Научная конференция",
                    Description = "Ежегодная научная конференция ученических проектов.\n\n1. Защита исследований в секциях.\n2. Демонстрация стендов.\n3. Награждение победителей.",
                    OwnerUserId = adminId, Scope = EventScope.School
                });

            await db.SaveChangesAsync();
        }
    }
}
