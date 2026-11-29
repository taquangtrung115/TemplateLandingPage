namespace OnePortal.Application.UseCases.V1.Queries.Restaurant.Reservations;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Restaurant.Reservations;

public sealed class GetRestaurantFloorQueryHandler(IRestaurantStore store) : IQueryHandler<GetRestaurantFloorQuery, FloorView>
{
    public Task<Result<FloorView>> Handle(GetRestaurantFloorQuery request, CancellationToken ct) => store.GetFloorAsync(ct);
}
