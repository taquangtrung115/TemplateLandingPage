namespace OnePortal.Tests.PhotoPrint.Unit.Application.UseCases.V1.Commands.Demos;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.PhotoPrint.Demos;
using OnePortal.Contract.Services.V1.PhotoPrint.Demos;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class PhotoPrintDemosCommandHandlerTests
{
    [Fact]
    public Task DeleteDemoCommandPreservesStoreResult()
    {
        var request = new DeleteDemoCommand(Guid.NewGuid());
        return HandlerResultAssertions.PreservesAsync<IPhotoPrintStore, object>(
            token => target => target.DeleteDemoAsync(request.Id, token),
            (target, token) => new DeleteDemoCommandHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }

    [Fact]
    public Task SaveDemoCommandPreservesStoreResult()
    {
        var request = new SaveDemoCommand(
            Id: Guid.NewGuid(),
            Input: new PhotoDemoInput(
                LinkedProductId: Guid.NewGuid(),
                Title: "Sample title",
                StyleCategory: "style category sample",
                Description: "description sample",
                PreviewImageUrl: "preview image url sample",
                TextureImageUrl: "texture image url sample",
                Model3DType: "model3dtype sample",
                WidthCm: 8.25m,
                HeightCm: 9.25m,
                FrameColor: "frame color sample",
                HasMatboard: true,
                IsFeatured: true,
                IsActive: true));
        return HandlerResultAssertions.PreservesAsync<IPhotoPrintStore, object>(
            token => target => target.SaveDemoAsync(request.Id, request.Input, token),
            (target, token) => new SaveDemoCommandHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }
}
