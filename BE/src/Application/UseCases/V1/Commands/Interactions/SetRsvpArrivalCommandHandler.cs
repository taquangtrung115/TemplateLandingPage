namespace OnePortal.Application.UseCases.V1.Commands.Interactions;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Interactions;
using OnePortal.Domain.Repositories;

public sealed class SetRsvpArrivalCommandHandler(IRsvpRepository entries, ICustomizationRepository customizations) :
    ICommandHandler<SetRsvpArrivalCommand, bool>
{
    public async Task<Result<bool>> Handle(SetRsvpArrivalCommand request, CancellationToken ct)
    {
        var site = await customizations.ReadAccessAsync(request.CustomizationId, ct);
        if (site is null) return Result.Failure<bool>(InteractionErrors.NotFound);
        if (!request.CurrentUserId.HasValue || (!request.IsAdmin && site.UserId != request.CurrentUserId.Value))
            return Result.Failure<bool>(InteractionErrors.AccessDenied);
        if (await customizations.ReadVersionAsync(request.CustomizationId, request.VersionId, ct) is null)
            return Result.Failure<bool>(InteractionErrors.NotFound);

        var entry = await entries.FindForArrivalAsync(request.VersionId, request.EntryId, ct);
        if (entry is null) return Result.Failure<bool>(InteractionErrors.NotFound);
        if (entry.AttendingStatus != "attending") return Result.Failure<bool>(InteractionErrors.NotAttending);
        if (entry.CheckedInAtUtc.HasValue == request.Input.CheckedIn) return Result.Success(true);
        if (entry.CheckedInAtUtc != request.Input.ExpectedCheckedInAt?.UtcDateTime)
            return Result.Failure<bool>(InteractionErrors.ArrivalConflict);
        var saved = await entries.SetArrivalAsync(request.VersionId, request.EntryId, entry.CheckedInAtUtc,
            request.Input.CheckedIn ? DateTime.UtcNow : null, request.Input.CheckedIn ? request.CurrentUserId : null, ct);
        return saved ? Result.Success(true) : Result.Failure<bool>(InteractionErrors.ArrivalConflict);
    }
}
