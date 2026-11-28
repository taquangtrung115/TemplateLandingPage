namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Attendance;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Attendance;

public sealed class GetTimesheetsQueryHandler(IHrmStore store) : IQueryHandler<GetTimesheetsQuery, IReadOnlyList<TimesheetView>>
{
    private readonly IHrmStore _store = store;

    public Task<Result<IReadOnlyList<TimesheetView>>> Handle(GetTimesheetsQuery request, CancellationToken cancellationToken) =>
        _store.GetTimesheetsAsync(request.Id, request.Self, request.Page, cancellationToken);
}
