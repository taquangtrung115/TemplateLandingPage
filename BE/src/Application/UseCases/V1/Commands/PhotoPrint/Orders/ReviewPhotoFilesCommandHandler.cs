namespace OnePortal.Application.UseCases.V1.Commands.PhotoPrint.Orders;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.PhotoPrint.Orders;

public sealed class ReviewPhotoFilesCommandHandler(IPhotoPrintStore store) : ICommandHandler<ReviewPhotoFilesCommand, object>
{
    public Task<Result<object>> Handle(ReviewPhotoFilesCommand request, CancellationToken ct) =>
        store.ReviewFilesAsync(request.Id, request.Input, ct);
}
