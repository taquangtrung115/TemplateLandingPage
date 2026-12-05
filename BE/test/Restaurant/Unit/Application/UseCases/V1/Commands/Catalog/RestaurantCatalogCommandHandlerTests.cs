namespace OnePortal.Tests.Restaurant.Unit.Application.UseCases.V1.Commands.Catalog;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Restaurant.Catalog;
using OnePortal.Contract.Services.V1.Restaurant.Catalog;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class RestaurantCatalogCommandHandlerTests
{
    [Fact]
    public Task SaveCategoryCommandPreservesStoreResult()
    {
        var request = new SaveCategoryCommand(Guid.NewGuid(), new CategoryInput("Sample record", 3, true));
        return HandlerResultAssertions.PreservesAsync<IRestaurantStore, Guid>(
            token => target => target.SaveCategoryAsync(request.Id, request.Input, token),
            (target, token) => new SaveCategoryCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }

    [Fact]
    public Task SaveDishCommandPreservesStoreResult()
    {
        var request = new SaveDishCommand(
            Id: Guid.NewGuid(),
            Input: new DishInput(
                CategoryId: Guid.NewGuid(),
                Name: "Sample record",
                Description: "description sample",
                ImagePath: "image path sample",
                Price: 12_000L,
                IsActive: true,
                Recipe: null));
        return HandlerResultAssertions.PreservesAsync<IRestaurantStore, Guid>(
            token => target => target.SaveDishAsync(request.Id, request.Input, token),
            (target, token) => new SaveDishCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }

    [Fact]
    public Task SaveIngredientCommandPreservesStoreResult()
    {
        var request = new SaveIngredientCommand(
            Id: Guid.NewGuid(),
            Input: new IngredientInput("TEST-001", "Sample record", "unit sample", 4.25m, true));
        return HandlerResultAssertions.PreservesAsync<IRestaurantStore, Guid>(
            token => target => target.SaveIngredientAsync(request.Id, request.Input, token),
            (target, token) => new SaveIngredientCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }

    [Fact]
    public Task SaveProfileCommandPreservesStoreResult()
    {
        var request = new SaveProfileCommand(new ProfileInput("Sample record", "address sample", "0912345678", 5, 6, 7));
        return HandlerResultAssertions.PreservesAsync<IRestaurantStore, ProfileView>(
            token => target => target.SaveProfileAsync(request.Input, token),
            (target, token) => new SaveProfileCommandHandler(target).Handle(request, token),
            new ProfileView("Sample record", "address sample", "0912345678", 5, 6, 7));
    }

    [Fact]
    public Task SaveTableCommandPreservesStoreResult()
    {
        var request = new SaveTableCommand(Guid.NewGuid(), new TableInput("TEST-001", "area sample", 4, true));
        return HandlerResultAssertions.PreservesAsync<IRestaurantStore, Guid>(
            token => target => target.SaveTableAsync(request.Id, request.Input, token),
            (target, token) => new SaveTableCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }
}
