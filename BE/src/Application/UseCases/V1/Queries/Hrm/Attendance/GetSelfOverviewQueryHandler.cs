namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Attendance;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Attendance;

public sealed class GetSelfOverviewQueryHandler(IHrmStore store) : IQueryHandler<GetSelfOverviewQuery, SelfOverviewView>
{
    private readonly IHrmStore _store = store;

    public Task<Result<SelfOverviewView>> Handle(GetSelfOverviewQuery request, CancellationToken cancellationToken) =>
        _store.GetSelfOverviewAsync(cancellationToken);
}
