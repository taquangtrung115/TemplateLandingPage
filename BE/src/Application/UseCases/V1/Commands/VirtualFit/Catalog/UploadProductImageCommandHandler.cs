namespace OnePortal.Application.UseCases.V1.Commands.VirtualFit.Catalog;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Catalog;

public sealed class UploadProductImageCommandHandler(IVirtualFitStore store) : ICommandHandler<UploadProductImageCommand, VfitImageView>
{
    public Task<Result<VfitImageView>> Handle(UploadProductImageCommand request, CancellationToken cancellationToken) =>
        store.UploadProductImageAsync(request.ProductId, request.Content, request.Length, cancellationToken);
}
