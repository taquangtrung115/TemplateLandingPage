namespace OnePortal.Contract.Services.V1.Reelmark.Content;

public sealed record RecipeBlock(string Tag, string? Text, IReadOnlyList<string>? Items);
public sealed record RecipeContent(string Slug, string Title, string Category, string Description, string? Hero,
    IReadOnlyList<RecipeBlock> Content, IReadOnlyList<string>? Products = null);
public sealed record PartnerContent(string Key, string Label, string? Image, string? Alt, string Description,
    IReadOnlyList<string> Items, string Button, IReadOnlyList<string> TitleLines);
public sealed record ReelmarkContactChannelsDto(string? ZaloUrl, string? ZaloQrImageUrl, string? FacebookUrl);
public sealed record ReelmarkContentView(IReadOnlyList<RecipeContent> Recipes, IReadOnlyList<PartnerContent> Partners,
    IReadOnlyDictionary<Guid, string>? ProductImages, int Revision, ReelmarkContactChannelsDto ContactChannels);
