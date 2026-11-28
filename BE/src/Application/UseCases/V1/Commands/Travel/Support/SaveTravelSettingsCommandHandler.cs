namespace OnePortal.Application.UseCases.V1.Commands.Travel.Support;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Travel.Support;

public sealed class SaveTravelSettingsCommandHandler(ITravelStore store) : ICommandHandler<SaveTravelSettingsCommand, object>
{
    private readonly ITravelStore _store = store;

    public Task<Result<object>> Handle(SaveTravelSettingsCommand request, CancellationToken cancellationToken) =>
        _store.SaveSettingsAsync(request.Input, cancellationToken);
}
