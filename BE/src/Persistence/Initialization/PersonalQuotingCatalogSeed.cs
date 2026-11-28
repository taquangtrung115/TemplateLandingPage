namespace OnePortal.Persistence.Initialization;

using OnePortal.Persistence.Data;

internal sealed class PersonalQuotingCatalogSeed : ITenantSeedStep
{
    public string AppKey => "quoting";
    public string Key => "workspace-catalog";
    public int Version => 2;
    public string TenantKey => "personal";

    public Task ApplyAsync(ApplicationDbContext context, string tenantName, CancellationToken cancellationToken) =>
        QuotingSeeder.AddWorkspaceCatalogAsync(context, tenantName, backfillLegacyGroups: false, cancellationToken);
}
