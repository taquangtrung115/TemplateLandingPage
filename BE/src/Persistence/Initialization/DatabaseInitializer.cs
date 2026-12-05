namespace OnePortal.Persistence.Initialization;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using OnePortal.Application.Services.Tenancy;
using OnePortal.Domain.Entities.Tenancy;

public static class DatabaseInitializer
{
    #region Seed registry
    public static IReadOnlyList<ITenantSeedStep> Steps { get; } =
        [new LandingFoundationSeed(), new QuotingFoundationSeed(), new PhotoPrintFoundationSeed(), new VirtualFitFoundationSeed(),
         new PersonalLandingCatalogSeed(), new PersonalQuotingCatalogSeed(),
         new TravelFoundationSeed(), new KrungTravelCatalogSeed(), new RestaurantFoundationSeed(), new HrmFoundationSeed(), new HrmDemoSeed(), new ReelmarkFoundationSeed()];
    #endregion

    #region Initialization
    public static Task InitializeAsync(ApplicationDbContext context, CancellationToken cancellationToken = default) => context.Database.MigrateAsync(cancellationToken);

    public static async Task InitializeTenantApplicationAsync(
        ApplicationDbContext context, string tenantKey, string appKey, CancellationToken cancellationToken = default)
    {
        if (!TenantDefaults.IsSupportedApplication(appKey))
            throw new InvalidOperationException("Unknown application key.");
        if ((await context.Database.GetPendingMigrationsAsync(cancellationToken)).Any())
            throw new InvalidOperationException("Run the schema migration before initializing a workspace application.");

        var tenantId = await context.Tenants.AsNoTracking()
            .Where(tenant => tenant.Key == tenantKey && tenant.IsActive)
            .Where(tenant => context.TenantApplications.IgnoreQueryFilters().Any(application =>
                application.TenantId == tenant.Id && application.AppKey == appKey && application.IsEnabled))
            .Select(tenant => (Guid?)tenant.Id).SingleOrDefaultAsync(cancellationToken);
        if (!tenantId.HasValue)
            throw new InvalidOperationException("The workspace is inactive or the application is not enabled.");

        await using var scoped = new ApplicationDbContext(context.GetOptions(), TenantContext.For(tenantId.Value, appKey));
        await ProvisionAsync(scoped, cancellationToken);
    }

    public static Task<bool> NeedsInitializationAsync(ApplicationDbContext context, CancellationToken cancellationToken = default) =>
        PendingApplications(context, readyOnly: true).AnyAsync(cancellationToken);

    public static async Task SeedAsync(ApplicationDbContext context, CancellationToken cancellationToken = default)
    {
        if (!context.Database.IsNpgsql()) return;
        // EF also invokes seeding after a downgrade, possibly before tenancy tables exist.
        if (!await context.Database.SqlQueryRaw<bool>("SELECT to_regclass('platform.\"Tenants\"') IS NOT NULL AS \"Value\"").SingleAsync(cancellationToken)) return;
        var existingApps = await context.Applications.Select(application => application.Id).ToListAsync(cancellationToken);
        foreach (var appKey in TenantDefaults.ApplicationKeys.Except(existingApps))
        {
            // A downgraded database can run an older schema through the current binary.
            if (appKey == "photoprint" && !await context.Database.SqlQueryRaw<bool>("SELECT to_regclass('photo.\"Products\"') IS NOT NULL AS \"Value\"").SingleAsync(cancellationToken)) continue;
            if (appKey == "virtualfit" && !await context.Database.SqlQueryRaw<bool>("SELECT to_regclass('vfit.\"Products\"') IS NOT NULL AS \"Value\"").SingleAsync(cancellationToken)) continue;
            if (appKey == "restaurant" && !await context.Database.SqlQueryRaw<bool>("SELECT to_regclass('restaurant.\"Profiles\"') IS NOT NULL AS \"Value\"").SingleAsync(cancellationToken)) continue;
            if (appKey == TenantDefaults.HrmKey && !await context.Database.SqlQueryRaw<bool>("SELECT to_regclass('hrm.\"Employees\"') IS NOT NULL AS \"Value\"").SingleAsync(cancellationToken)) continue;
            if (appKey == TenantDefaults.ReelmarkKey && !await context.Database.SqlQueryRaw<bool>("SELECT to_regclass('reelmark.\"Content\"') IS NOT NULL AS \"Value\"").SingleAsync(cancellationToken)) continue;
            if (appKey == "travel" && !await context.Database.SqlQueryRaw<bool>("SELECT to_regclass('travel.\"Tours\"') IS NOT NULL AS \"Value\"").SingleAsync(cancellationToken)) continue;
            context.Applications.Add(PlatformApplication.Create(appKey, appKey switch
            {
                "landing" => "Landing Page", "quoting" => "Quoting", "photoprint" => "Photo Print", "travel" => "Travel",
                "virtualfit" => "VirtualFit Store", "restaurant" => "Nhà hàng",
                TenantDefaults.HrmKey => "HRM & Payroll",
                TenantDefaults.ReelmarkKey => "Reelmark",
                _ => throw new InvalidOperationException("Unknown application key.")
            }));
        }
        if (!await context.SystemSeedHistory.AnyAsync(history => history.Id == "platform-v1", cancellationToken))
            context.SystemSeedHistory.Add(SystemSeedHistory.Complete("platform-v1", 1));
        await context.SaveChangesAsync(cancellationToken);

        var options = context.GetOptions();
        var pending = await PendingApplications(context, readyOnly: false)
            .OrderBy(application => application.TenantId).ThenBy(application => application.AppKey)
            .Select(application => new { application.TenantId, application.AppKey })
            .ToListAsync(cancellationToken);
        foreach (var batch in pending.Chunk(50))
        foreach (var application in batch)
        {
            var scopedOptions = context.Database.CurrentTransaction is null ? options
                : new DbContextOptionsBuilder<ApplicationDbContext>(options).UseNpgsql(context.Database.GetDbConnection()).Options;
            await using var scoped = new ApplicationDbContext(scopedOptions, TenantContext.For(application.TenantId, application.AppKey));
            if (context.Database.CurrentTransaction is not null)
                await scoped.Database.UseTransactionAsync(context.Database.CurrentTransaction.GetDbTransaction(), cancellationToken);
            await ProvisionAsync(scoped, cancellationToken);
        }
    }

    private static IQueryable<TenantApplication> PendingApplications(ApplicationDbContext context, bool readyOnly)
    {
        var enabled = context.TenantApplications.IgnoreQueryFilters().AsNoTracking()
            .Where(application => application.IsEnabled &&
                context.Tenants.Any(tenant => tenant.Id == application.TenantId && tenant.IsActive));
        if (readyOnly) enabled = enabled.Where(application => application.ProvisioningStatus == "Ready");

        var pending = enabled.Where(application => false);
        foreach (var scope in Steps.GroupBy(step => new { step.AppKey, step.TenantKey }))
        {
            var appKey = scope.Key.AppKey;
            var tenantKey = scope.Key.TenantKey;
            var version = scope.Max(step => step.Version);
            var applications = enabled.Where(application => application.AppKey == appKey &&
                (application.SeedVersion < version || application.ProvisioningStatus != "Ready"));
            if (tenantKey is not null)
                applications = applications.Where(application => context.Tenants.Any(tenant =>
                    tenant.Id == application.TenantId && tenant.Key == tenantKey));
            pending = pending.Union(applications);
        }
        return pending;
    }

    public static async Task ProvisionAsync(ApplicationDbContext context, CancellationToken cancellationToken = default, IReadOnlyList<ITenantSeedStep>? seedSteps = null)
    {
        // EF migration seeding already owns a transaction, shared with this tenant-scoped context.
        if (context.Database.CurrentTransaction is not null)
        {
            await ApplyStepsAsync(context, seedSteps ?? Steps, cancellationToken);
            return;
        }
        try
        {
            await context.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                context.ChangeTracker.Clear();
                await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
                await ApplyStepsAsync(context, seedSteps ?? Steps, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            });
        }
        catch
        {
            context.ChangeTracker.Clear();
            var application = await context.TenantApplications.SingleOrDefaultAsync(application => application.AppKey == context.CurrentAppKey, cancellationToken);
            if (application is not null) { application.MarkFailed(); await context.SaveChangesAsync(cancellationToken); }
            throw;
        }
    }

    private static async Task ApplyStepsAsync(ApplicationDbContext context, IReadOnlyList<ITenantSeedStep> seedSteps, CancellationToken cancellationToken)
    {
        await context.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({context.CurrentTenantId.ToString() + ":" + context.CurrentAppKey}, 0))", cancellationToken);
        var application = await context.TenantApplications.SingleOrDefaultAsync(application => application.AppKey == context.CurrentAppKey && application.IsEnabled, cancellationToken);
        if (application is null) return;
        var tenant = await context.Tenants.AsNoTracking().Where(tenant => tenant.Id == context.CurrentTenantId && tenant.IsActive)
            .Select(tenant => new { tenant.Key, tenant.Name }).SingleOrDefaultAsync(cancellationToken);
        if (tenant is null) return;
        var applicableSteps = seedSteps.Where(step => step.AppKey == context.CurrentAppKey &&
            (step.TenantKey is null || step.TenantKey == tenant.Key)).OrderBy(step => step.Version).ThenBy(step => step.Key).ToArray();
        var completed = await context.TenantSeedHistory.AsNoTracking().Where(history => history.AppKey == context.CurrentAppKey)
            .Select(history => new { history.SeedKey, history.Version }).ToListAsync(cancellationToken);
        foreach (var step in applicableSteps)
        {
            if (completed.Any(history => history.SeedKey == step.Key && history.Version == step.Version)) continue;
            await step.ApplyAsync(context, tenant.Name, cancellationToken);
            context.TenantSeedHistory.Add(TenantSeedHistory.Complete(context.CurrentTenantId, step.AppKey, step.Key, step.Version));
        }
        application.MarkReady(Math.Max(application.SeedVersion, applicableSteps.Max(step => step.Version)));
        await context.SaveChangesAsync(cancellationToken);
    }

    public static async Task BootstrapAdministratorAsync(ApplicationDbContext context, IConfiguration configuration, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(configuration["Tenancy:BootstrapPlatformAdminUserId"], out var userId)) return;
        var historyKey = "bootstrap-admin:" + userId.ToString("N");
        await context.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            context.ChangeTracker.Clear();
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            await context.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({historyKey}, 0))", cancellationToken);
            if (await context.SystemSeedHistory.AnyAsync(history => history.Id == historyKey, cancellationToken)) return;
            var user = await context.Users.SingleOrDefaultAsync(user => user.Id == userId && user.IsActive, cancellationToken)
                ?? throw new InvalidOperationException("The configured platform administrator does not exist or is inactive.");
            user.SetPlatformAdmin(true);
            context.SystemSeedHistory.Add(SystemSeedHistory.Complete(historyKey, 1));
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        });
    }
    #endregion
}
