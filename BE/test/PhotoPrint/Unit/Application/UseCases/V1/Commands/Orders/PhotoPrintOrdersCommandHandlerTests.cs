namespace OnePortal.Tests.PhotoPrint.Unit.Application.UseCases.V1.Commands.Orders;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.PhotoPrint.Orders;
using OnePortal.Contract.Services.V1.PhotoPrint;
using OnePortal.Contract.Services.V1.PhotoPrint.Orders;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class PhotoPrintOrdersCommandHandlerTests
{
    [Fact]
    public Task CreateOrderCommandPreservesStoreResult()
    {
        var request = new CreateOrderCommand(
            Input: new PhotoOrderInput(
                CustomerName: "customer name sample",
                CustomerPhone: "customer phone sample",
                CustomerEmail: "customer email sample",
                DeliveryAddress: "delivery address sample",
                DeliveryMethod: "delivery method sample",
                PaymentMethod: "payment method sample",
                Notes: "notes sample",
                Items: [new PhotoOrderItemInput(
                    ProductId: Guid.NewGuid(),
                    SizeLabel: "size label sample",
                    WidthCm: 3.25m,
                    HeightCm: 4.25m,
                    SurfaceName: "surface name sample",
                    FinishingNames: null,
                    TurnaroundMode: "turnaround mode sample",
                    Quantity: 9,
                    PhotoFiles: null,
                    SendAlbumLater: true,
                    AlbumUrl: "album url sample",
                    ProductOptions: null,
                    ComboGroupId: Guid.NewGuid())]));
        return HandlerResultAssertions.PreservesAsync<IPhotoPrintStore, object>(
            token => target => target.CreateOrderAsync(request.Input, token),
            (target, token) => new CreateOrderCommandHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }

    [Fact]
    public Task ReviewPhotoFilesCommandPreservesStoreResult()
    {
        var request = new ReviewPhotoFilesCommand(
            Id: Guid.NewGuid(),
            Input: new PhotoFileReviewInput("decision sample", "note sample", 4));
        return HandlerResultAssertions.PreservesAsync<IPhotoPrintStore, object>(
            token => target => target.ReviewFilesAsync(request.Id, request.Input, token),
            (target, token) => new ReviewPhotoFilesCommandHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }

    [Fact]
    public Task SetOrderStatusCommandPreservesStoreResult()
    {
        var request = new SetOrderStatusCommand(Guid.NewGuid(), new PhotoStatusInput("Pending", 3, "admin note sample"));
        return HandlerResultAssertions.PreservesAsync<IPhotoPrintStore, object>(
            token => target => target.SetOrderStatusAsync(request.Id, request.Input, token),
            (target, token) => new SetOrderStatusCommandHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }
}
