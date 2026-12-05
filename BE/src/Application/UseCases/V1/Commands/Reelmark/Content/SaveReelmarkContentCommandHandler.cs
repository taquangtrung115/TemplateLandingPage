namespace OnePortal.Application.UseCases.V1.Commands.Reelmark.Content;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Reelmark.Content;

public sealed class SaveReelmarkContentCommandHandler(IReelmarkStore store) : ICommandHandler<SaveReelmarkContentCommand, ReelmarkContentView>
{
    private readonly IReelmarkStore _store = store;

    public Task<Result<ReelmarkContentView>> Handle(SaveReelmarkContentCommand request, CancellationToken cancellationToken) =>
        _store.SaveContentAsync(request, cancellationToken);
}
