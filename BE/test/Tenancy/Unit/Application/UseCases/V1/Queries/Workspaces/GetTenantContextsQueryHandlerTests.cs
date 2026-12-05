namespace OnePortal.Tests.Tenancy.Unit.Application.UseCases.V1.Queries.Workspaces;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.Services.Tenancy;
using OnePortal.Application.UseCases.V1.Queries.Tenancy;
using OnePortal.Contract.Services.V1.Tenancy;
using Xunit;

public sealed class GetTenantContextsQueryHandlerTests
{
    [Fact]
    public async Task AnonymousUserCannotEnumerateWorkspaceMemberships()
    {
        var store = new Mock<ITenantStore>(MockBehavior.Strict);
        var handler = new GetTenantContextsQueryHandler(store.Object, new RequestActor());

        var result = await handler.Handle(new GetTenantContextsQuery("quoting"), default);

        Assert.Equal("Tenancy.Forbidden", result.Error.Code);
        store.VerifyNoOtherCalls();
    }
}
