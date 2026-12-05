namespace OnePortal.Tests.Tenancy.Unit.Application.UseCases.V1.Queries.Workspaces;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.Services.Tenancy;
using OnePortal.Application.UseCases.V1.Queries.Tenancy;
using OnePortal.Contract.Services.V1.Tenancy;
using Xunit;

public sealed class GetTenantMembersQueryHandlerTests
{
    [Fact]
    public async Task WorkspaceAdminCannotListMembersFromAnotherApp()
    {
        var tenantId = Guid.NewGuid();
        var actor = new RequestActor();
        actor.Initialize(Guid.NewGuid(), false, "Admin");
        var store = new Mock<ITenantStore>(MockBehavior.Strict);
        var handler = new GetTenantMembersQueryHandler(store.Object, actor, TenantContext.For(tenantId, "landing"));

        var result = await handler.Handle(new GetTenantMembersQuery(tenantId, "quoting"), default);

        Assert.Equal("Tenancy.Forbidden", result.Error.Code);
        store.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(2, 2, 2, 2)]
    [InlineData(int.MaxValue, 1000, 2_147_483_500, 100)]
    public async Task ReadsOneExtraMemberAndClampsPagingWithoutOverflow(int page, int size, int skip, int limit)
    {
        using var cancellation = new CancellationTokenSource();
        var tenantId = Guid.NewGuid();
        var actor = new RequestActor();
        actor.Initialize(Guid.NewGuid(), false, "Admin");
        var rows = Enumerable.Range(1, limit + 1).Select(i =>
            new TenantMemberDto(Guid.NewGuid(), $"member{i}@example.test", $"Member {i}", "User", true, true)).ToArray();
        var store = new Mock<ITenantStore>(MockBehavior.Strict);
        store.Setup(x => x.GetMembersAsync(tenantId, "quoting", skip, limit + 1, cancellation.Token)).ReturnsAsync(rows);
        var handler = new GetTenantMembersQueryHandler(store.Object, actor, TenantContext.For(tenantId, "quoting"));

        var result = await handler.Handle(new GetTenantMembersQuery(tenantId, "quoting", page, size), cancellation.Token);

        Assert.True(result.Value.HasMore);
        Assert.Equal(limit, result.Value.Items.Count);
        Assert.Equal(rows.Take(limit), result.Value.Items);
    }
}
