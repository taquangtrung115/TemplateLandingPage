namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Insurance;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Insurance;

public sealed class ListRulesQueryHandler(IHrmStore store) : IQueryHandler<ListRulesQuery, IReadOnlyList<StatutoryRuleView>>
{
    private readonly IHrmStore _store = store;

    public Task<Result<IReadOnlyList<StatutoryRuleView>>> Handle(ListRulesQuery request, CancellationToken cancellationToken) =>
        _store.ListRulesAsync(cancellationToken);
}
