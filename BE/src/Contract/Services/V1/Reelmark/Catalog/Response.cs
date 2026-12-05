namespace OnePortal.Contract.Services.V1.Reelmark.Catalog;

public sealed record ReelmarkProductView(Guid Id, string Code, string Name, string? Description, string Unit,
    string? ImageUrl, Guid? GroupId, string? CategoryName, bool UsesCustomImage = false);
public sealed record ReelmarkProductPage(IReadOnlyList<ReelmarkProductView> Items, bool HasMore);
