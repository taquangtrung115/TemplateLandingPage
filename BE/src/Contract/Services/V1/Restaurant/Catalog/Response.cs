namespace OnePortal.Contract.Services.V1.Restaurant.Catalog;

public sealed record ProfileView(string Name, string Address, string Phone, int OpensAtMinute, int ClosesAtMinute, int BookingMinutes);
public sealed record CategoryView(Guid Id, string Name, int SortOrder, bool IsActive);
public sealed record TableView(Guid Id, string Code, string Area, int Seats, bool IsActive);
public sealed record IngredientView(Guid Id, string Code, string Name, string Unit, decimal OnHand, decimal ReorderLevel, bool IsActive);
public sealed record RecipePart(Guid IngredientId, decimal Quantity);
public sealed record DishView(Guid Id, Guid CategoryId, string Name, string Description, string ImagePath, long Price, bool IsActive);
public sealed record PublicMenuView(ProfileView Profile, IReadOnlyList<CategoryView> Categories, IReadOnlyList<DishView> Dishes, IReadOnlyList<TableView> Tables);
public sealed record SaleOptionsView(IReadOnlyList<DishView> Dishes, IReadOnlyList<TableView> Tables);
public sealed record CatalogView(ProfileView Profile, IReadOnlyList<CategoryView> Categories, IReadOnlyList<DishView> Dishes, IReadOnlyList<TableView> Tables, IReadOnlyList<IngredientView> Ingredients, IReadOnlyDictionary<Guid, RecipePart[]> Recipes);
