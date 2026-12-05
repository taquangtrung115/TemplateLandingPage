namespace OnePortal.Tests.Hrm.Unit.Application.UseCases.V1.Queries.Contracts;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.Hrm.Contracts;
using OnePortal.Contract.Services.V1.Hrm.Contracts;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class HrmContractsQueryHandlerTests
{
    [Fact]
    public Task ListAddendumsQueryPreservesStoreResult()
    {
        var request = new ListAddendumsQuery(Guid.NewGuid());
        return HandlerResultAssertions.PreservesAsync<IHrmStore, IReadOnlyList<AddendumView>>(
            token => target => target.ListAddendumsAsync(request.Id, token),
            (target, token) => new ListAddendumsQueryHandler(target).Handle(request, token),
            []);
    }

    [Fact]
    public Task ListContractsQueryPreservesStoreResult()
    {
        var request = new ListContractsQuery(2, Guid.NewGuid(), 4);
        return HandlerResultAssertions.PreservesAsync<IHrmStore, IReadOnlyList<LaborContractView>>(
            token => target => target.ListContractsAsync(request.ExpiringDays, request.EmployeeId, request.Page, token),
            (target, token) => new ListContractsQueryHandler(target).Handle(request, token),
            []);
    }
}
