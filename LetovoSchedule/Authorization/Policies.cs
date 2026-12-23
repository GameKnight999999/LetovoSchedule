using System.Security.Claims;
using LetovoSchedule.Data;
using Microsoft.AspNetCore.Authorization;

namespace LetovoSchedule.Authorization;

/// <summary>
/// Имена политик авторизации.
/// </summary>
public static class Policies
{
    /// <summary>Только администратор (добавление/изменение расписания, все обращения).</summary>
    public const string AdminOnly = "AdminOnly";

    /// <summary>Владелец ресурса или администратор.</summary>
    public const string OwnerOrAdmin = "OwnerOrAdmin";
}

/// <summary>
/// Требование политики OwnerOrAdmin: пользователь должен быть владельцем
/// ресурса (IOwnedResource) либо администратором.
/// </summary>
public sealed class OwnerOrAdminRequirement : IAuthorizationRequirement;

/// <summary>
/// Обработчик политики владельца. Ресурс передаётся через
/// IAuthorizationService.AuthorizeAsync(user, resource, Policies.OwnerOrAdmin).
/// </summary>
public sealed class OwnerOrAdminHandler : AuthorizationHandler<OwnerOrAdminRequirement, IOwnedResource>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OwnerOrAdminRequirement requirement,
        IOwnedResource resource)
    {
        if (context.User.IsInRole(DbSeeder.AdminRole))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrEmpty(userId) &&
            string.Equals(resource.OwnerUserId, userId, StringComparison.Ordinal))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

/// <summary>
/// Ресурс, у которого есть владелец (пользователь-создатель).
/// </summary>
public interface IOwnedResource
{
    string? OwnerUserId { get; }
}
