namespace OnePortal.Application.UseCases.V1.Commands.VirtualFit.Catalog;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Catalog;

public sealed class SaveSkusCommandHandler(IVirtualFitStore store) : ICommandHandler<SaveSkusCommand, VfitProductView>
{
    public Task<Result<VfitProductView>> Handle(SaveSkusCommand request, CancellationToken cancellationToken) =>
        store.SaveSkusAsync(request.Id, request.Input, cancellationToken);
}
