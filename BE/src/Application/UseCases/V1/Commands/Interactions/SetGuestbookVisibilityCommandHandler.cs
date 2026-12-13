namespace OnePortal.Application.UseCases.V1.Commands.Interactions;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Interactions;
using OnePortal.Domain.Repositories;
using OnePortal.Domain.Abstractions.Repositories;

public sealed class SetGuestbookVisibilityCommandHandler(IGuestbookRepository entries, ICustomizationRepository customizations, IUnitOfWork unitOfWork) :
    ICommandHandler<SetGuestbookVisibilityCommand, bool>
{
    public async Task<Result<bool>> Handle(SetGuestbookVisibilityCommand request, CancellationToken ct)
    {
        var site = await customizations.ReadAccessAsync(request.CustomizationId, ct);
        if (site is null) return Result.Failure<bool>(InteractionErrors.NotFound);
        if (!request.CurrentUserId.HasValue || (!request.IsAdmin && site.UserId != request.CurrentUserId.Value))
            return Result.Failure<bool>(InteractionErrors.AccessDenied);
        if (await customizations.ReadVersionAsync(request.CustomizationId, request.VersionId, ct) is null)
            return Result.Failure<bool>(InteractionErrors.NotFound);

        var entry = await entries.GetByIdAsync(request.EntryId, ct);
        if (entry is null || entry.CustomizationVersionId != request.VersionId || entry.CustomizationId != request.CustomizationId)
            return Result.Failure<bool>(InteractionErrors.NotFound);
        entry.Moderate(request.Hidden, request.CurrentUserId.Value);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success(true);
    }
}
