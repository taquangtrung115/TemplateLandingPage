namespace OnePortal.Application.UseCases.V1.Queries.Automation;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Tenancy.Helpers;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Automation;

public sealed class ListAutomationJobsQueryHandler(IAutomationJobStore store, IRequestActor actor)
    : IQueryHandler<ListAutomationJobsQuery, IReadOnlyList<AutomationJobView>>
{
    public async Task<Result<IReadOnlyList<AutomationJobView>>> Handle(ListAutomationJobsQuery request, CancellationToken cancellationToken)
    {
        if (!actor.IsPlatformAdmin) return Result.Failure<IReadOnlyList<AutomationJobView>>(TenancyErrors.Forbidden);
        return Result.Success(await store.ListAsync(cancellationToken));
    }
}
