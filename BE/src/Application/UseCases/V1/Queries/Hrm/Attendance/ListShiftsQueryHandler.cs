namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Attendance;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Attendance;

public sealed class ListShiftsQueryHandler(IHrmStore store) : IQueryHandler<ListShiftsQuery, IReadOnlyList<ShiftView>>
{
    private readonly IHrmStore _store = store;

    public Task<Result<IReadOnlyList<ShiftView>>> Handle(ListShiftsQuery request, CancellationToken cancellationToken) =>
        _store.ListShiftsAsync(cancellationToken);
}
