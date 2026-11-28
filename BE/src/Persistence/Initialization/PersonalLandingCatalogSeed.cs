namespace OnePortal.Persistence.Initialization;

using OnePortal.Persistence.Data;

internal sealed class PersonalLandingCatalogSeed : ITenantSeedStep
{
    public string AppKey => "landing";
    public string Key => "workspace-catalog";
    public int Version => 2;
    public string TenantKey => "personal";

    public async Task ApplyAsync(ApplicationDbContext context, string tenantName, CancellationToken cancellationToken)
    {
        await DataSeeder.SeedWorkspaceCatalogAsync(context, cancellationToken);
        await TemplateCatalogSeeder.SeedAsync(context, cancellationToken);
    }
}
