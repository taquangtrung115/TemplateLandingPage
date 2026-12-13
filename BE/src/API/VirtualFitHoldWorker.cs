namespace OnePortal.API;

using Microsoft.EntityFrameworkCore;
using OnePortal.Application.Abstractions;
using OnePortal.Application.Services.Tenancy;
using OnePortal.Persistence;

internal sealed class VirtualFitHoldWorker(IServiceScopeFactory scopes, ILogger<VirtualFitHoldWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scan = scopes.CreateAsyncScope();
                var db = scan.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var now = DateTime.UtcNow;
                // Discover only identifiers across tenants. The write rechecks expiry and revision under the tenant lock.
                var due = await (from order in db.VfitOrders.IgnoreQueryFilters().AsNoTracking()
                                 join tenant in db.Tenants on order.TenantId equals tenant.Id
                                 join app in db.TenantApplications.IgnoreQueryFilters() on tenant.Id equals app.TenantId
                                 where tenant.IsActive && app.AppKey == "virtualfit" && app.IsEnabled && app.ProvisioningStatus == "Ready"
                                     && order.HoldUntilUtc <= now && order.PaymentMethod != "Cod"
                                     && (order.PaymentStatus == "Unpaid" || order.PaymentStatus == "Failed")
                                     && (order.OrderStatus == "Pending" || order.OrderStatus == "Confirmed" || order.OrderStatus == "Packing")
                                 orderby order.HoldUntilUtc, order.Id
                                 select new { order.Id, order.TenantId, order.Revision }).Take(250).ToListAsync(stoppingToken);
                foreach (var item in due)
                {
                    await using var scope = scopes.CreateAsyncScope();
                    scope.ServiceProvider.GetRequiredService<TenantContext>().Initialize(item.TenantId, "virtualfit");
                    var result = await scope.ServiceProvider.GetRequiredService<IVirtualFitStore>().ExpireHoldAsync(item.Id, item.Revision, stoppingToken);
                    if (result.IsFailure) log.LogWarning("Hold expiry for {OrderId} deferred: {Code}", item.Id, result.Error.Code);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception error) { log.LogError(error, "VirtualFit hold expiry failed"); }
        }
    }
}
