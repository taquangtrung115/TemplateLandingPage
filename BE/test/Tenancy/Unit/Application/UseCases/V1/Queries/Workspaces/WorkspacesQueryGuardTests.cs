namespace OnePortal.Tests.Tenancy.Unit.Application.UseCases.V1.Queries.Workspaces;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.Services.Tenancy;
using OnePortal.Application.UseCases.V1.Queries.Tenancy;
using OnePortal.Application.UseCases.V1.Tenancy.Helpers;
using OnePortal.Contract.Services.V1.Tenancy;
using Xunit;

public sealed class WorkspacesQueryGuardTests
{
    [Fact]
    public async Task GetRegistrationQuery_WithoutWorkspaceScope()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new GetRegistrationQuery();
        var store = new Mock<ITenantStore>(MockBehavior.Strict);
        var handler = new GetRegistrationQueryHandler(store.Object, new TenantContext());

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(TenancyErrors.NotFound, result.Error);
        store.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetTenantAuditQuery_WithoutWorkspacePermission()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new GetTenantAuditQuery("tenant key sample", "Confirm", 4);
        var store = new Mock<ITenantStore>(MockBehavior.Strict);
        var handler = new GetTenantAuditQueryHandler(store.Object, new RequestActor());

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(TenancyErrors.Forbidden, result.Error);
        store.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetTenantDetailQuery_WithoutWorkspacePermission()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new GetTenantDetailQuery(Guid.NewGuid(), "tenant key sample");
        var store = new Mock<ITenantStore>(MockBehavior.Strict);
        var handler = new GetTenantDetailQueryHandler(store.Object, new RequestActor());

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(TenancyErrors.Forbidden, result.Error);
        store.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetTenantMembersQuery_WithoutWorkspacePermission()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new GetTenantMembersQuery(Guid.NewGuid(), "app key sample", 4, 20);
        var store = new Mock<ITenantStore>(MockBehavior.Strict);
        var handler = new GetTenantMembersQueryHandler(store.Object, new RequestActor(), new TenantContext());

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(TenancyErrors.Forbidden, result.Error);
        store.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetTenantUsersQuery_WithoutWorkspacePermission()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new GetTenantUsersQuery(Guid.NewGuid(), "sample", 4, 20);
        var store = new Mock<ITenantStore>(MockBehavior.Strict);
        var handler = new GetTenantUsersQueryHandler(store.Object, new RequestActor());

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(TenancyErrors.Forbidden, result.Error);
        store.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SearchTenantsQuery_WithoutWorkspacePermission()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new SearchTenantsQuery(2, 20, "sample");
        var store = new Mock<ITenantStore>(MockBehavior.Strict);
        var handler = new SearchTenantsQueryHandler(store.Object, new RequestActor());

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(TenancyErrors.Forbidden, result.Error);
        store.VerifyNoOtherCalls();
    }
}
