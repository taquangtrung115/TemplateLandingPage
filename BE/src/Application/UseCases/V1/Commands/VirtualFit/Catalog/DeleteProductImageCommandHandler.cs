namespace OnePortal.Application.UseCases.V1.Commands.VirtualFit.Catalog;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Catalog;

public sealed class DeleteProductImageCommandHandler(IVirtualFitStore store) : ICommandHandler<DeleteProductImageCommand, bool>
{
    public Task<Result<bool>> Handle(DeleteProductImageCommand request, CancellationToken cancellationToken) =>
        store.DeleteProductImageAsync(request.ProductId, request.ImageId, cancellationToken);
}
