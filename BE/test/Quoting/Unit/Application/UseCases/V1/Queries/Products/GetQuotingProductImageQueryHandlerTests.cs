namespace OnePortal.Tests.Quoting.Unit.Application.UseCases.V1.Queries.Products;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.Quoting.Products;
using OnePortal.Contract.Services.V1.Quoting.Products;
using Xunit;

public sealed class GetQuotingProductImageQueryHandlerTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReturnsImageBytesAndMimeTypeOrNotFound(bool missing)
    {
        var image = new QuotingProductImageContentDto([1, 2, 3], "image/png");
        var service = new Mock<IQuotingProductImageService>(MockBehavior.Strict);
        service.Setup(x => x.GetAsync("file.png", default)).ReturnsAsync(missing ? null : image);

        var result = await new GetQuotingProductImageQueryHandler(service.Object)
            .Handle(new GetQuotingProductImageQuery("file.png"), default);

        if (missing) Assert.Equal("QuotingProductImage.NotFound", result.Error.Code);
        else
        {
            Assert.Same(image.Data, result.Value.Data);
            Assert.Equal("image/png", result.Value.ContentType);
        }
    }
}
