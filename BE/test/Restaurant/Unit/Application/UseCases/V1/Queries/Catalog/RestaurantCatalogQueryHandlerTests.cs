namespace OnePortal.Tests.Restaurant.Unit.Application.UseCases.V1.Queries.Catalog;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.Restaurant.Catalog;
using OnePortal.Contract.Services.V1.Restaurant.Catalog;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class RestaurantCatalogQueryHandlerTests
{
    [Fact]
    public Task GetCatalogQueryPreservesStoreResult()
    {
        var request = new GetCatalogQuery();
        return HandlerResultAssertions.PreservesAsync<IRestaurantStore, CatalogView>(
            token => target => target.GetCatalogAsync(token),
            (target, token) => new GetCatalogQueryHandler(target).Handle(request, token),
            new CatalogView(
                Profile: new ProfileView("Sample record", "address sample", "0912345678", 5, 6, 7),
                Categories: [],
                Dishes: [],
                Tables: [],
                Ingredients: [],
                Recipes: new Dictionary<Guid, RecipePart[]>()));
    }

    [Fact]
    public Task GetIngredientsQueryPreservesStoreResult()
    {
        var request = new GetIngredientsQuery();
        return HandlerResultAssertions.PreservesAsync<IRestaurantStore, IReadOnlyList<IngredientView>>(
            token => target => target.GetIngredientsAsync(token),
            (target, token) => new GetIngredientsQueryHandler(target).Handle(request, token),
            []);
    }

    [Fact]
    public Task GetPublicMenuQueryPreservesStoreResult()
    {
        var request = new GetPublicMenuQuery();
        return HandlerResultAssertions.PreservesAsync<IRestaurantStore, PublicMenuView>(
            token => target => target.GetPublicMenuAsync(token),
            (target, token) => new GetPublicMenuQueryHandler(target).Handle(request, token),
            new PublicMenuView(new ProfileView("Sample record", "address sample", "0912345678", 5, 6, 7), [], [], []));
    }

    [Fact]
    public Task GetSaleOptionsQueryPreservesStoreResult()
    {
        var request = new GetSaleOptionsQuery();
        return HandlerResultAssertions.PreservesAsync<IRestaurantStore, SaleOptionsView>(
            token => target => target.GetSaleOptionsAsync(token),
            (target, token) => new GetSaleOptionsQueryHandler(target).Handle(request, token),
            new SaleOptionsView([], []));
    }
}
