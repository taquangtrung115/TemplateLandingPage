namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Requests;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Requests;

public sealed class ListVehiclesQueryHandler(IHrmStore store) : IQueryHandler<ListVehiclesQuery, IReadOnlyList<VehicleView>>
{
    private readonly IHrmStore _store = store;

    public Task<Result<IReadOnlyList<VehicleView>>> Handle(ListVehiclesQuery request, CancellationToken cancellationToken) =>
        _store.ListVehiclesAsync(request.Self, cancellationToken);
}
