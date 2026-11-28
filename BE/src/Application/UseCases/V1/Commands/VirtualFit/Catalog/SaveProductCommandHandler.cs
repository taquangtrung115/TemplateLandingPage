namespace OnePortal.Application.UseCases.V1.Commands.VirtualFit.Catalog;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Catalog;

public sealed class SaveProductCommandHandler(IVirtualFitStore store) : ICommandHandler<SaveProductCommand, VfitProductView>
{
    public Task<Result<VfitProductView>> Handle(SaveProductCommand request, CancellationToken cancellationToken) =>
        store.SaveProductAsync(request.Id, request.Input, cancellationToken);
}
