using LetovoSchedule.Authorization;
using LetovoSchedule.Data;
using Microsoft.AspNetCore.Authorization;
using Xunit;

namespace LetovoSchedule.Tests.Unit;

public class OwnerOrAdminHandlerTests
{
    private static readonly OwnerOrAdminHandler Handler = new();
    private static readonly OwnerOnlyHandler OwnerOnly = new();

    private sealed class Resource(string? owner) : IOwnedResource
    {
        public string? OwnerUserId { get; } = owner;
    }

    private static async Task<bool> IsAllowedAsync(System.Security.Claims.ClaimsPrincipal user, IOwnedResource resource)
    {
        var requirement = new OwnerOrAdminRequirement();
        var context = new AuthorizationHandlerContext([requirement], user, resource);
        await Handler.HandleAsync(context);
        return context.HasSucceeded;
    }

    [Fact]
    public async Task Owner_IsAllowed()
    {
        Assert.True(await IsAllowedAsync(TestHelpers.User("u1"), new Resource("u1")));
    }

    [Fact]
    public async Task Stranger_IsDenied()
    {
        Assert.False(await IsAllowedAsync(TestHelpers.User("u2"), new Resource("u1")));
    }

    [Fact]
    public async Task Admin_IsAllowed_ForForeignResource()
    {
        Assert.True(await IsAllowedAsync(TestHelpers.Admin("admin"), new Resource("u1")));
    }

    [Fact]
    public async Task Anonymous_IsDenied()
    {
        Assert.False(await IsAllowedAsync(TestHelpers.Principal(null), new Resource("u1")));
    }

    [Fact]
    public async Task ResourceWithoutOwner_IsDenied_ForRegularUser()
    {
        Assert.False(await IsAllowedAsync(TestHelpers.User("u1"), new Resource(null)));
    }

    private static async Task<bool> IsOwnerOnlyAllowedAsync(System.Security.Claims.ClaimsPrincipal user, IOwnedResource resource)
    {
        var requirement = new OwnerOnlyRequirement();
        var context = new AuthorizationHandlerContext([requirement], user, resource);
        await OwnerOnly.HandleAsync(context);
        return context.HasSucceeded;
    }

    [Fact]
    public async Task OwnerOnly_OwnerIsAllowed_AdminIsDenied_ForForeignPersonalResource()
    {
        Assert.True(await IsOwnerOnlyAllowedAsync(TestHelpers.User("u1"), new Resource("u1")));
        Assert.False(await IsOwnerOnlyAllowedAsync(TestHelpers.Admin("admin"), new Resource("u1")));
        Assert.False(await IsOwnerOnlyAllowedAsync(TestHelpers.User("u2"), new Resource("u1")));
    }
}
