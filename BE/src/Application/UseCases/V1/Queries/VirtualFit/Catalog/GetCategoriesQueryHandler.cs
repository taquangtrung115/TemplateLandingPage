namespace OnePortal.Application.UseCases.V1.Queries.VirtualFit.Catalog;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Catalog;

public sealed class GetCategoriesQueryHandler(IVirtualFitStore store) : IQueryHandler<GetCategoriesQuery, IReadOnlyList<VfitCategoryView>>
{
    public Task<Result<IReadOnlyList<VfitCategoryView>>> Handle(GetCategoriesQuery request, CancellationToken cancellationToken) =>
        store.GetCategoriesAsync(request.IncludeInactive, cancellationToken);
}
