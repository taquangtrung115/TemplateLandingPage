namespace OnePortal.Application.UseCases.V1.Commands.Restaurant.Stock;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Restaurant.Stock;

public sealed class PostStockCommandHandler(IRestaurantStore store) : ICommandHandler<PostStockCommand, Guid>
{
    private readonly IRestaurantStore _store = store;

    public Task<Result<Guid>> Handle(PostStockCommand request, CancellationToken cancellationToken) =>
        _store.PostStockAsync(request.Input, cancellationToken);
}
