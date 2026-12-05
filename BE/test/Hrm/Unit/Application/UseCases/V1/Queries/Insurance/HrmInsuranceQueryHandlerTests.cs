namespace OnePortal.Tests.Hrm.Unit.Application.UseCases.V1.Queries.Insurance;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.Hrm.Insurance;
using OnePortal.Contract.Services.V1.Hrm.Insurance;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class HrmInsuranceQueryHandlerTests
{
    [Fact]
    public Task ListInsuranceContributionsQueryPreservesStoreResult()
    {
        var request = new ListInsuranceContributionsQuery(Guid.NewGuid(), 3);
        return HandlerResultAssertions.PreservesAsync<IHrmStore, IReadOnlyList<InsuranceContributionView>>(
            token => target => target.ListInsuranceContributionsAsync(request.PeriodId, request.Page, token),
            (target, token) => new ListInsuranceContributionsQueryHandler(target).Handle(request, token),
            []);
    }

    [Fact]
    public Task ListInsuranceDeclarationsQueryPreservesStoreResult()
    {
        var request = new ListInsuranceDeclarationsQuery(2027, 3);
        return HandlerResultAssertions.PreservesAsync<IHrmStore, IReadOnlyList<InsuranceDeclarationView>>(
            token => target => target.ListInsuranceDeclarationsAsync(request.Year, request.Page, token),
            (target, token) => new ListInsuranceDeclarationsQueryHandler(target).Handle(request, token),
            []);
    }

    [Fact]
    public Task ListInsuranceProfilesQueryPreservesStoreResult()
    {
        var request = new ListInsuranceProfilesQuery(true, 3);
        return HandlerResultAssertions.PreservesAsync<IHrmStore, IReadOnlyList<InsuranceProfileView>>(
            token => target => target.ListInsuranceProfilesAsync(request.Self, request.Page, token),
            (target, token) => new ListInsuranceProfilesQueryHandler(target).Handle(request, token),
            []);
    }

    [Fact]
    public Task ListRulesQueryPreservesStoreResult()
    {
        var request = new ListRulesQuery();
        return HandlerResultAssertions.PreservesAsync<IHrmStore, IReadOnlyList<StatutoryRuleView>>(
            token => target => target.ListRulesAsync(token),
            (target, token) => new ListRulesQueryHandler(target).Handle(request, token),
            []);
    }
}
