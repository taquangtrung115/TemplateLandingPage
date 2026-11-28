namespace OnePortal.Application.UseCases.V1.Queries.Tenancy;

using OnePortal.Contract.Services.V1.Tenancy;
using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Tenancy.Helpers;
using OnePortal.Contract.Abstractions.Shared;

public sealed class GetTenantMembersQueryHandler(ITenantStore store, IRequestActor actor, ITenantContext scope) : IQueryHandler<GetTenantMembersQuery, GetTenantMembersResult>
{
    #region Queries
    public async Task<Result<GetTenantMembersResult>> Handle(GetTenantMembersQuery request, CancellationToken cancellationToken)
    {
        if (!actor.IsPlatformAdmin && !(actor.Role == "Admin" && scope.TenantId == request.TenantId && scope.AppKey == request.AppKey))
            return Result.Failure<GetTenantMembersResult>(TenancyErrors.Forbidden);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var page = Math.Clamp(request.Page, 1, int.MaxValue / pageSize);
        var rows = await store.GetMembersAsync(request.TenantId, request.AppKey, (page - 1) * pageSize, pageSize + 1, cancellationToken);
        return Result.Success(new GetTenantMembersResult(rows.Take(pageSize).ToArray(), rows.Count > pageSize));
    }
    #endregion
}
