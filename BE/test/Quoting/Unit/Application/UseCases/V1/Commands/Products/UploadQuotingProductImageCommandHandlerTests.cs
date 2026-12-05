namespace OnePortal.Tests.Quoting.Unit.Application.UseCases.V1.Commands.Products;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Quoting.Products;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Quoting.Products;
using Xunit;

public sealed class UploadQuotingProductImageCommandHandlerTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PreservesImageMetadataOrTheStorageError(bool rejected)
    {
        using var bytes = new MemoryStream([1, 2, 3]);
        using var cancellation = new CancellationTokenSource();
        var storage = new Mock<IQuotingProductImageService>(MockBehavior.Strict);
        var image = new UploadedQuotingProductImageDto("/images/file.png", "file.png", "image/png", 200, 300, 3);
        var error = new Error("QuotingProductImage.Invalid", "Unsupported image.");
        storage.Setup(x => x.UploadAsync(bytes, "image/png", cancellation.Token))
            .ReturnsAsync(rejected ? Result.Failure<UploadedQuotingProductImageDto>(error) : Result.Success(image));

        var result = await new UploadQuotingProductImageCommandHandler(storage.Object)
            .Handle(new UploadQuotingProductImageCommand(bytes, "image/png", bytes.Length), cancellation.Token);

        if (rejected) Assert.Equal(error, result.Error);
        else Assert.Equal(new UploadQuotingProductImageResult(image), result.Value);
    }
}
