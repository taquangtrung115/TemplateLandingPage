namespace OnePortal.Application.UseCases.V1.Commands.Restaurant.Catalog;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Restaurant.Catalog;

public sealed class SaveProfileCommandHandler(IRestaurantStore store) : ICommandHandler<SaveProfileCommand, ProfileView>
{
    private readonly IRestaurantStore _store = store;

    public Task<Result<ProfileView>> Handle(SaveProfileCommand request, CancellationToken cancellationToken) =>
        _store.SaveProfileAsync(request.Input, cancellationToken);
}
