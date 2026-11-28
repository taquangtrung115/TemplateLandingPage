namespace OnePortal.Application.UseCases.V1.Commands.Restaurant.Catalog;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Restaurant.Catalog;

public sealed class SaveTableCommandHandler(IRestaurantStore store) : ICommandHandler<SaveTableCommand, Guid>
{
    private readonly IRestaurantStore _store = store;

    public Task<Result<Guid>> Handle(SaveTableCommand request, CancellationToken cancellationToken) =>
        _store.SaveTableAsync(request.Id, request.Input, cancellationToken);
}
