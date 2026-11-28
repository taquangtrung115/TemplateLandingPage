namespace OnePortal.VerificationSeed;

using System.Text.Json;
using OnePortal.Domain.Entities.Categories;
using OnePortal.Domain.Entities.Customizations;
using OnePortal.Domain.Entities.Interactions;
using OnePortal.Domain.Entities.NavigationMenus;
using OnePortal.Domain.Entities.Products;
using OnePortal.Domain.Entities.Templates;
using OnePortal.Persistence;

internal static class LandingDemoData
{
    private static readonly (string Groom, string Bride)[] Couples = [("Minh", "Lan"), ("Nam", "Mai"), ("Hải", "Linh"), ("An", "Vy"), ("Long", "Hà")];
    private static readonly string[] Styles = ["Vườn hoa", "Gốm trắng", "Nắng sớm", "Chiều thu"];

    internal static async Task AddAsync(ApplicationDbContext context, Guid adminId, CancellationToken cancellationToken)
    {
        var publications = new List<(UserCustomization Draft, CustomizationVersion Version)>();
        for (var index = 0; index < DemoDataSeed.MinimumRows; index++)
        {
            var code = $"landing-demo-{index + 1:00}";
            var (groom, bride) = Couples[index % Couples.Length];
            var theme = $"{Styles[index / Couples.Length]} · {groom} và {bride}";
            var config = JsonSerializer.Serialize(new { couple = new { groom, bride } });
            var category = Category.Create(theme, code, "Mẫu thiệp mời sự kiện", "Layout", 10 + index);
            var template = Template.Create(theme, code, "Thiệp mời và xác nhận tham dự", category.Id, category.Name,
                "/catalog-previews/catalog-wedding-01-cover.svg", null, null, null, null, null, config);
            var draft = UserCustomization.Create(adminId, template.Id, theme, code, config);
            var version = CustomizationVersion.Create(draft, Guid.NewGuid(), code);
            version.Publish();
            publications.Add((draft, version));
            context.AddRange(category, template, draft, version, CustomizationSlugAlias.Create(draft.Id, code + "-old"),
                NavigationMenu.Create(theme, $"/templates?category={category.Slug}", null, 10 + index),
                Product.Create(theme, template.Description, 49_000 + 4_000 * index),
                RsvpEntry.Create(version.Id, draft.Id, $"Khách mời mẫu {index + 1:00}", $"rsvp-{index + 1:00}@example.test", null, "yes", 2, null, "Hẹn gặp hai bạn!"),
                GuestbookEntry.Create(version.Id, draft.Id, $"Khách mời mẫu {index + 1:00}", "Chúc hai bạn có một ngày thật đẹp!"));
        }
        // A published draft and its version reference each other, so insert both before setting the pointer.
        await context.SaveChangesAsync(cancellationToken);
        foreach (var (draft, version) in publications) draft.SetPublication(version.Id);
    }
}
