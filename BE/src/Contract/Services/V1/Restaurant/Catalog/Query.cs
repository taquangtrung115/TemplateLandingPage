namespace OnePortal.Contract.Services.V1.Restaurant.Catalog;

using OnePortal.Contract.Abstractions.Message;

public sealed record GetPublicMenuQuery : IQuery<PublicMenuView>;
public sealed record GetCatalogQuery : IQuery<CatalogView>;
public sealed record GetIngredientsQuery : IQuery<IReadOnlyList<IngredientView>>;
public sealed record GetSaleOptionsQuery : IQuery<SaleOptionsView>;
