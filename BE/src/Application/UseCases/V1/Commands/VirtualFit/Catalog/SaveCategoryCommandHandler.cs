namespace OnePortal.Application.UseCases.V1.Commands.VirtualFit.Catalog;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Catalog;

public sealed class SaveCategoryCommandHandler(IVirtualFitStore store) : ICommandHandler<SaveCategoryCommand, VfitCategoryView>
{
    public Task<Result<VfitCategoryView>> Handle(SaveCategoryCommand request, CancellationToken cancellationToken) =>
        store.SaveCategoryAsync(request.Id, request.Input, cancellationToken);
}
