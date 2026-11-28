namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Appraisal;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Appraisal;

public sealed class ListCyclesQueryHandler(IHrmStore store) : IQueryHandler<ListCyclesQuery, IReadOnlyList<CycleView>>
{
    private readonly IHrmStore _store = store;

    public Task<Result<IReadOnlyList<CycleView>>> Handle(ListCyclesQuery request, CancellationToken cancellationToken) =>
        _store.ListCyclesAsync(cancellationToken);
}
