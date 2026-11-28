namespace OnePortal.Application.UseCases.V1.Commands.VirtualFit.Catalog;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Catalog;

public sealed class DeleteCategoryCommandHandler(IVirtualFitStore store) : ICommandHandler<DeleteCategoryCommand, bool>
{
    public Task<Result<bool>> Handle(DeleteCategoryCommand request, CancellationToken cancellationToken) =>
        store.DeleteCategoryAsync(request.Id, cancellationToken);
}
