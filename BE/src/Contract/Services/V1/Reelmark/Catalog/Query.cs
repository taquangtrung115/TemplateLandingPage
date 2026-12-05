namespace OnePortal.Contract.Services.V1.Reelmark.Catalog;

using OnePortal.Contract.Abstractions.Message;

public sealed record GetReelmarkProductsQuery(int Page) : IQuery<ReelmarkProductPage>;
