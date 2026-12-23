using System.Security.Claims;
using LetovoSchedule.Data;

namespace LetovoSchedule.Services;

public interface IFeedbackService
{
    Task<ServiceResult<int>> CreateAsync(string message, string? contact, string? authorUserId, CancellationToken ct = default);
    Task<IReadOnlyList<Feedback>> GetForUserAsync(ClaimsPrincipal actor, CancellationToken ct = default);
    Task<ServiceResult> DeleteAsync(int id, ClaimsPrincipal actor, CancellationToken ct = default);
}
