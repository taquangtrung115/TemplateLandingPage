namespace OnePortal.VerificationSeed;

using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using OnePortal.Application.Services.Tenancy;
using OnePortal.Domain.Entities.Tenancy;
using OnePortal.Domain.Entities.Users;
using OnePortal.Infrastructure.Services;
using OnePortal.Persistence;
using OnePortal.Persistence.Initialization;

internal static class DemoDataSeed
{
    internal const int MinimumRows = 20;
    private const string WorkspaceKey = "oneportal-demo";
    private const string WorkspaceName = "OnePortal Demo";

    internal static async Task ApplyAsync(ApplicationDbContext database, DbContextOptions<ApplicationDbContext> options, Guid adminId)
    {
        var tenant = await database.Tenants.SingleOrDefaultAsync(row => row.Key == WorkspaceKey);
        if (tenant is null)
        {
            tenant = Tenant.Create(WorkspaceKey, WorkspaceName);
            database.Tenants.Add(tenant);
            await database.SaveChangesAsync();
        }
        if (!tenant.IsActive || tenant.Name != WorkspaceName)
            throw new InvalidOperationException("The reserved demo workspace was renamed or locked.");

        var people = await EnsurePeopleAsync(database);
        foreach (var step in DemoSteps(people, adminId))
        {
            await using var scoped = new ApplicationDbContext(options, TenantContext.For(tenant.Id, step.AppKey));
            if (step.AppKey == "landing")
                await EnsureMembershipsAsync(scoped, people, adminId);
            if (!await scoped.TenantApplications.AnyAsync())
            {
                scoped.TenantApplications.Add(TenantApplication.Create(tenant.Id, step.AppKey));
                await scoped.SaveChangesAsync();
            }
            // Provision the real catalogs first; demo samples reference their data.
            await DatabaseInitializer.ProvisionAsync(scoped);
            await DatabaseInitializer.ProvisionAsync(scoped, seedSteps: [step]);
            await VerifyAsync(scoped);
        }
        Console.WriteLine($"Demo workspace: /t/{tenant.Key}");
    }

    private static async Task<Guid[]> EnsurePeopleAsync(ApplicationDbContext database)
    {
        var emails = Enumerable.Range(1, MinimumRows).Select(index => $"demo-{index:00}@oneportal.test").ToList();
        var existing = await database.Users.AsNoTracking().Where(row => emails.Contains(row.Email))
            .ToDictionaryAsync(row => row.Email, row => row.Id);
        var hasher = new PasswordHasher();
        foreach (var (email, index) in emails.Select((email, index) => (email, index)))
        {
            if (existing.ContainsKey(email)) continue;
            var user = User.Create(email, hasher.HashPassword(RandomNumberGenerator.GetHexString(32)), $"Thành viên mẫu {index + 1:00}", "User");
            database.Users.Add(user);
            existing.Add(email, user.Id);
        }
        await database.SaveChangesAsync();
        return emails.Select(email => existing[email]).ToArray();
    }

    private static async Task EnsureMembershipsAsync(ApplicationDbContext scoped, Guid[] people, Guid adminId)
    {
        var current = (await scoped.TenantWorkspaceMemberships.AsNoTracking().Select(row => row.UserId).ToListAsync()).ToHashSet();
        foreach (var userId in people.Append(adminId).Where(userId => !current.Contains(userId)))
            scoped.TenantWorkspaceMemberships.Add(TenantWorkspaceMembership.Create(scoped.CurrentTenantId, userId, userId == adminId ? "Admin" : "User"));
        await scoped.SaveChangesAsync();
    }

    private static async Task VerifyAsync(ApplicationDbContext scoped)
    {
        var tables = scoped.Model.GetEntityTypes()
            .Where(entity => ApplicationDbContext.ApplicationFor(entity.ClrType) == scoped.CurrentAppKey && entity.FindProperty("TenantId") is not null)
            .Select(entity => (Schema: entity.GetSchema() ?? "public", Name: entity.GetTableName()!))
            .Distinct().OrderBy(table => table.Name);
        foreach (var (schema, name) in tables)
        {
            var isConfiguration = (schema, name) is ("travel", "Settings") or ("restaurant", "Profiles")
                or ("vfit", "StorePaymentConfigs") or ("photo", "ContactConfigs") or ("hrm", "StatutoryRules");
            var sql = $"SELECT count(*) AS \"Value\" FROM {Quote(schema)}.{Quote(name)} WHERE \"TenantId\" = {{0}}";
            var count = await scoped.Database.SqlQueryRaw<long>(sql, scoped.CurrentTenantId).SingleAsync();
            Console.WriteLine($"{schema}.{name}: {count}{(isConfiguration ? " (configuration)" : "")}");
            if (!isConfiguration && count < MinimumRows)
                throw new InvalidOperationException($"Demo table {schema}.{name} has only {count} rows.");
        }
    }

    private static string Quote(string name) => "\"" + name.Replace("\"", "\"\"") + "\"";

    private static IEnumerable<DemoStep> DemoSteps(Guid[] people, Guid adminId) =>
    [
        new("landing", (context, ct) => LandingDemoData.AddAsync(context, adminId, ct)),
        new("quoting", (context, ct) => QuotingDemoData.AddAsync(context, adminId, ct)),
        new("photoprint", (context, ct) => PhotoPrintDemoData.AddAsync(context, people, ct)),
        new("virtualfit", VirtualFitDemoData.AddAsync),
        new("restaurant", RestaurantDemoData.AddAsync),
        new("travel", TravelDemoData.AddAsync),
        new("hrm", (context, ct) => HrmDemoData.AddAsync(context, people, adminId, ct)),
    ];

    private sealed record DemoStep(string AppKey, Func<ApplicationDbContext, CancellationToken, Task> Run) : ITenantSeedStep
    {
        public string Key => "local-demo-dataset";
        public int Version => 1;
        public string TenantKey => WorkspaceKey;

        public Task ApplyAsync(ApplicationDbContext context, string tenantName, CancellationToken cancellationToken) => Run(context, cancellationToken);
    }
}
