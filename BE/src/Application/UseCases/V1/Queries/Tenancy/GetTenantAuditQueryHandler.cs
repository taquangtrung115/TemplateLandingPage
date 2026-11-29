namespace OnePortal.Application.UseCases.V1.Queries.Tenancy;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Tenancy.Helpers;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Tenancy;

public sealed class GetTenantAuditQueryHandler(ITenantStore store, IRequestActor actor) : IQueryHandler<GetTenantAuditQuery, TenantAuditPage>
{
    public async Task<Result<TenantAuditPage>> Handle(GetTenantAuditQuery query, CancellationToken ct)
    {
        if (!actor.IsPlatformAdmin) return Result.Failure<TenantAuditPage>(TenancyErrors.Forbidden);
        if (query.Page is < 1 or > 10000 || query.TenantKey?.Length > 63 || query.Action?.Length > 48)
            return Result.Failure<TenantAuditPage>(TenancyErrors.Invalid);
        return Result.Success(await store.GetAuditAsync(query.TenantKey?.Trim().ToLowerInvariant(), query.Action?.Trim(), query.Page, ct));
    }
}
