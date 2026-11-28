namespace OnePortal.Application.UseCases.V1.Queries.VirtualFit.Catalog;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Catalog;

public sealed class GetProductImageQueryHandler(IVirtualFitStore store) : IQueryHandler<GetProductImageQuery, VfitImageFile>
{
    public Task<Result<VfitImageFile>> Handle(GetProductImageQuery request, CancellationToken cancellationToken) =>
        store.GetProductImageAsync(request.Id, cancellationToken);
}
