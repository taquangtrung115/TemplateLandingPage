namespace OnePortal.Persistence.Initialization;

using Microsoft.EntityFrameworkCore;
using OnePortal.Domain.Entities.Travel;

public sealed class TravelFoundationSeed : ITenantSeedStep
{
    public string AppKey => "travel";
    public string Key => "foundation";
    public int Version => 1;

    public async Task ApplyAsync(ApplicationDbContext context, string tenantName, CancellationToken cancellationToken)
    {
        if (!await context.TravelSettings.AnyAsync(cancellationToken))
            context.TravelSettings.Add(new TravelSettings { Brand = tenantName });
    }
}
