namespace OnePortal.Application.UseCases.V1.Commands.Restaurant.Catalog;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Restaurant.Catalog;

public sealed class SaveCategoryCommandHandler(IRestaurantStore store) : ICommandHandler<SaveCategoryCommand, Guid>
{
    private readonly IRestaurantStore _store = store;

    public Task<Result<Guid>> Handle(SaveCategoryCommand request, CancellationToken cancellationToken) =>
        _store.SaveCategoryAsync(request.Id, request.Input, cancellationToken);
}
