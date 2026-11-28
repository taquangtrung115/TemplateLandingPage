namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Attendance;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Attendance;

public sealed class ListHolidaysQueryHandler(IHrmStore store) : IQueryHandler<ListHolidaysQuery, IReadOnlyList<HolidayView>>
{
    private readonly IHrmStore _store = store;

    public Task<Result<IReadOnlyList<HolidayView>>> Handle(ListHolidaysQuery request, CancellationToken cancellationToken) =>
        _store.ListHolidaysAsync(request.Year, cancellationToken);
}
