namespace OnePortal.Tests.PhotoPrint.Unit.Application.UseCases.V1.Queries.Uploads;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.Services.Tenancy;
using OnePortal.Application.UseCases.V1.Queries.PhotoPrint.Uploads;
using OnePortal.Contract.Services.V1.PhotoPrint.Uploads;
using Xunit;

public sealed class GetPhotoFileQueryHandlerTests
{
    private const string PrivateFile = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa.png";

    [Fact]
    public async Task GuestCannotReadUnpublishedPhotoWithoutPreviewAccess()
    {
        var scope = TenantContext.For(Guid.NewGuid(), "photoprint");
        var storage = new Mock<IPhotoFileStorage>(MockBehavior.Strict);
        var store = new Mock<IPhotoPrintStore>(MockBehavior.Strict);
        store.Setup(x => x.IsPublishedUploadAsync(PrivateFile, default)).ReturnsAsync(false);
        var handler = new GetPhotoFileQueryHandler(storage.Object, scope, new RequestActor(), store.Object,
            Mock.Of<IPhotoUploadPreview>(MockBehavior.Strict));

        var result = await handler.Handle(new GetPhotoFileQuery(PrivateFile), default);

        Assert.Equal("PhotoPrint.NotFound", result.Error.Code);
        storage.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ValidPreviewUsesWorkspaceStorageAndMapsStorageFailure(bool unavailable)
    {
        using var cancellation = new CancellationTokenSource();
        using var bytes = new MemoryStream([1, 2, 3]);
        var file = new PhotoDownloadResponse(bytes, "image/png");
        var tenantId = Guid.NewGuid();
        var scope = TenantContext.For(tenantId, "photoprint");
        var preview = new Mock<IPhotoUploadPreview>(MockBehavior.Strict);
        preview.Setup(x => x.IsValid(tenantId, PrivateFile, "preview-token")).Returns(true);
        var storage = new Mock<IPhotoFileStorage>(MockBehavior.Strict);
        var read = storage.Setup(x => x.OpenAsync(tenantId, PrivateFile, "image/png", cancellation.Token));
        if (unavailable) read.ThrowsAsync(new HttpRequestException("Storage unavailable"));
        else read.ReturnsAsync(file);
        var handler = new GetPhotoFileQueryHandler(storage.Object, scope, new RequestActor(),
            Mock.Of<IPhotoPrintStore>(MockBehavior.Strict), preview.Object);

        var result = await handler.Handle(new GetPhotoFileQuery(PrivateFile, "preview-token"), cancellation.Token);

        if (unavailable) Assert.Equal("PhotoPrint.StorageUnavailable", result.Error.Code);
        else Assert.Same(file, result.Value);
    }
}
