using System.Security.Claims;
using LetovoSchedule.Authorization;
using LetovoSchedule.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LetovoSchedule.Services;

public sealed class FeedbackService(
    IDbContextFactory<ApplicationDbContext> dbFactory,
    IAuthorizationService authorization,
    ILogger<FeedbackService> logger) : IFeedbackService
{
    public async Task<ServiceResult<int>> CreateAsync(string message, string? contact, string? authorUserId, CancellationToken ct = default)
    {
        message = message.Trim();
        contact = string.IsNullOrWhiteSpace(contact) ? null : contact.Trim();

        if (string.IsNullOrWhiteSpace(message)) return ServiceResult<int>.Fail("Введите сообщение.");
        if (message.Length > 2000) return ServiceResult<int>.Fail("Сообщение не должно превышать 2000 символов.");
        if (contact is { Length: > 200 }) return ServiceResult<int>.Fail("Контакт не должен превышать 200 символов.");

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var feedback = new Feedback
        {
            Message = message,
            Contact = contact,
            AuthorUserId = authorUserId,
            CreatedAt = DateTime.Now
        };

        db.Feedbacks.Add(feedback);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            logger.LogWarning(ex, "Не удалось сохранить обращение");
            return ServiceResult<int>.Fail("Не удалось отправить сообщение. Попробуйте ещё раз.");
        }

        logger.LogInformation("Создано обращение {FeedbackId} автором {UserId}", feedback.Id, authorUserId ?? "аноним");
        return ServiceResult<int>.Ok(feedback.Id);
    }

    public async Task<IReadOnlyList<Feedback>> GetForUserAsync(ClaimsPrincipal actor, CancellationToken ct = default)
    {
        var userId = actor.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return [];
        }

        var isAdmin = actor.IsInRole(DbSeeder.AdminRole);
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var query = db.Feedbacks.AsNoTracking();
        if (!isAdmin)
        {
            query = query.Where(f => f.AuthorUserId == userId);
        }

        return await query.OrderByDescending(f => f.CreatedAt).ToListAsync(ct);
    }

    public async Task<ServiceResult> DeleteAsync(int id, ClaimsPrincipal actor, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var feedback = await db.Feedbacks.SingleOrDefaultAsync(f => f.Id == id, ct);
        if (feedback is null)
        {
            return ServiceResult.Ok();
        }

        if (!(await authorization.AuthorizeAsync(actor, feedback, Policies.OwnerOrAdmin)).Succeeded)
        {
            logger.LogWarning("Пользователь {User} пытался удалить чужое обращение {FeedbackId}", actor.Identity?.Name, id);
            return ServiceResult.Fail("Недостаточно прав для удаления этого сообщения.");
        }

        db.Feedbacks.Remove(feedback);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Удалено обращение {FeedbackId} пользователем {User}", id, actor.Identity?.Name);
        return ServiceResult.Ok();
    }
}
