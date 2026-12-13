namespace OnePortal.Tests.PhotoPrint.Unit.Application.UseCases.V1.Commands.Uploads;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.Services.Tenancy;
using OnePortal.Application.UseCases.V1.Commands.PhotoPrint.Uploads;
using OnePortal.Contract.Services.V1.PhotoPrint.Uploads;
using Xunit;

public sealed class UploadPhotoCommandHandlerTests
{
    [Theory]
    [InlineData("landing", "print", "PhotoPrint.Forbidden")]
    [InlineData("photoprint", "unknown", "PhotoPrint.Invalid")]
    [InlineData("photoprint", "qr", "PhotoPrint.Forbidden")]
    [InlineData("photoprint", "print", "PhotoPrint.Invalid")]
    public async Task RejectsWrongScopeRoleOrFileFormatBeforeWriting(string app, string kind, string error)
    {
        using var content = new MemoryStream(new byte[12]);
        var storage = new Mock<IPhotoFileStorage>(MockBehavior.Strict);
        var preview = new Mock<IPhotoUploadPreview>(MockBehavior.Strict);
        var handler = new UploadPhotoCommandHandler(storage.Object, TenantContext.For(Guid.NewGuid(), app), new RequestActor(), preview.Object, Mock.Of<IPhotoPrintStore>());

        var result = await handler.Handle(new UploadPhotoCommand(content, content.Length, kind), default);

        Assert.Equal(error, result.Error.Code);
        storage.VerifyNoOtherCalls();
        preview.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SavesPrivateImageInItsWorkspaceAndRewindsTheStream()
    {
        using var cancellation = new CancellationTokenSource();
        using var content = new MemoryStream([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a, 0, 0, 0, 0]);
        var tenantId = Guid.NewGuid();
        var scope = new TenantContext();
        scope.Initialize(tenantId, "photoprint", "photo-shop");
        var storage = new Mock<IPhotoFileStorage>(MockBehavior.Strict);
        var preview = new Mock<IPhotoUploadPreview>(MockBehavior.Strict);
        storage.Setup(x => x.Inspect(content)).Returns((800, 600));
        string? savedName = null;
        storage.Setup(x => x.SaveAsync(tenantId, It.IsAny<string>(), "image/png", content, content.Length, cancellation.Token))
            .Callback<Guid, string, string, Stream, long, CancellationToken>((_, name, _, stream, _, _) =>
            {
                Assert.Equal(0, stream.Position);
                savedName = name;
            }).Returns(Task.CompletedTask);
        preview.Setup(x => x.Issue(tenantId, It.IsAny<string>())).Returns("view token");
        var handler = new UploadPhotoCommandHandler(storage.Object, scope, new RequestActor(), preview.Object, Mock.Of<IPhotoPrintStore>());

        var result = await handler.Handle(new UploadPhotoCommand(content, content.Length, null), cancellation.Token);

        Assert.True(result.IsSuccess);
        Assert.Matches("^[a-f0-9]{32}\\.png$", savedName!);
        Assert.Equal("/api/v1/photoprint/uploads/" + savedName, result.Value.FileUrl);
        Assert.Equal("/t/photo-shop" + result.Value.FileUrl, result.Value.TenantFileUrl);
        Assert.Equal(result.Value.TenantFileUrl + "?preview=view%20token", result.Value.ThumbnailUrl);
        preview.Verify(x => x.Issue(tenantId, savedName!), Times.Once);
    }
}
