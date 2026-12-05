namespace OnePortal.Persistence.Initialization;

using OnePortal.Domain.Entities.Tenancy;
using OnePortal.Domain.Entities.Reelmark;
using Microsoft.EntityFrameworkCore;

public sealed class ReelmarkFoundationSeed : ITenantSeedStep
{
    public string AppKey => TenantDefaults.ReelmarkKey;
    public string Key => "reelmark-foundation";
    public int Version => 1;

    public async Task ApplyAsync(ApplicationDbContext context, string tenantName, CancellationToken cancellationToken)
    {
        if (await context.ReelmarkContents.AnyAsync(cancellationToken)) return;
        context.ReelmarkContents.Add(new ReelmarkContent
        {
            RecipesJson = await ReadAsync("recipes", cancellationToken),
            PartnersJson = await ReadAsync("partners", cancellationToken)
        });
    }

    private static async Task<string> ReadAsync(string name, CancellationToken cancellationToken)
    {
        var file = $"OnePortal.Persistence.Data.Reelmark.{name}.json";
        await using var stream = typeof(ReelmarkFoundationSeed).Assembly.GetManifestResourceStream(file)
            ?? throw new InvalidOperationException($"Missing Reelmark seed resource {file}.");
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync(cancellationToken);
    }
}
