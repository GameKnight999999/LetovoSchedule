using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LetovoSchedule.Data;

/// <summary>
/// Применяет миграции, создаёт роли и начальные данные.
/// </summary>
public static class DbInitializer
{
    public const string AdminRole = "Admin";
    public const string AdminEmail = "admin@letovoschedule.local";
    public const string AdminPassword = "Admin123!";

    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DbInitializer));

        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        if (!await roleManager.RoleExistsAsync(AdminRole))
        {
            await roleManager.CreateAsync(new IdentityRole(AdminRole));
        }

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = await userManager.FindByEmailAsync(AdminEmail);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = AdminEmail,
                Email = AdminEmail,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(admin, AdminPassword);
            if (!result.Succeeded)
            {
                logger.LogError("Не удалось создать администратора: {Errors}",
                    string.Join("; ", result.Errors.Select(e => e.Description)));
                return;
            }

            await userManager.AddToRoleAsync(admin, AdminRole);
            logger.LogInformation("Создан администратор {Email} с ролью {Role}", AdminEmail, AdminRole);
        }

        if (!await db.Events.AnyAsync())
        {
            db.Events.AddRange(
                new ScheduleEvent
                {
                    StartsAt = new DateTime(2026, 12, 20, 10, 0, 0),
                    Title = "Открытый день",
                    Description = "День открытых дверей для родителей и будущих учеников школы Летово. Экскурсии по кампусу и встречи с преподавателями."
                },
                new ScheduleEvent
                {
                    StartsAt = new DateTime(2026, 12, 25, 18, 0, 0),
                    Title = "Новогодний концерт",
                    Description = "Праздничный концерт с участием учеников и учителей. Начало в 18:00 в актовом зале."
                },
                new ScheduleEvent
                {
                    StartsAt = new DateTime(2027, 1, 15, 15, 30, 0),
                    Title = "Научная конференция",
                    Description = "Ежегодная научная конференция ученических проектов. Защита исследований в секциях."
                });

            await db.SaveChangesAsync();
        }
    }
}
