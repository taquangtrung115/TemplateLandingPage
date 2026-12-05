namespace OnePortal.Tests.Quoting.Unit.Application.UseCases.V1.Queries.Products;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.Quoting.Products;
using OnePortal.Contract.Services.V1.Quoting.Products;
using OnePortal.Domain.Repositories.Quoting;
using Xunit;

public sealed class ProductsQueryGuardTests
{
    [Fact]
    public async Task GetQuotingProductByIdQuery_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new GetQuotingProductByIdQuery(Guid.NewGuid());
        var productRepository = new Mock<IQuotingProductRepository>(MockBehavior.Strict);
        productRepository.Setup(target => target.GetForReadAsync(request.Id, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new GetQuotingProductByIdQueryHandler(productRepository.Object);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(QuotingProductErrors.NotFound, result.Error);
        productRepository.Verify(target => target.GetForReadAsync(request.Id, cancellation.Token), Times.Once);
        productRepository.VerifyNoOtherCalls();
    }
}
