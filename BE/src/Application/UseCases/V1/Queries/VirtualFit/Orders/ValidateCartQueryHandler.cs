namespace OnePortal.Application.UseCases.V1.Queries.VirtualFit.Orders;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Orders;

public sealed class ValidateCartQueryHandler(IVirtualFitStore store) : IQueryHandler<ValidateCartQuery, IReadOnlyList<VfitCartSkuView>>
{
    public Task<Result<IReadOnlyList<VfitCartSkuView>>> Handle(ValidateCartQuery request, CancellationToken cancellationToken) =>
        store.ValidateCartAsync(request.Items, cancellationToken);
}
