namespace OnePortal.Application.UseCases.V1.Commands.VirtualFit.Catalog;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Catalog;

public sealed class DeleteProductCommandHandler(IVirtualFitStore store) : ICommandHandler<DeleteProductCommand, bool>
{
    public Task<Result<bool>> Handle(DeleteProductCommand request, CancellationToken cancellationToken) =>
        store.DeleteProductAsync(request.Id, cancellationToken);
}
