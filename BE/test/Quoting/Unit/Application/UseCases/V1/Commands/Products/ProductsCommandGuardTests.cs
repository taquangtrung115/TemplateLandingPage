namespace OnePortal.Tests.Quoting.Unit.Application.UseCases.V1.Commands.Products;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Quoting.Products;
using OnePortal.Contract.Services.V1.Quoting.Products;
using OnePortal.Domain.Abstractions.Repositories;
using OnePortal.Domain.Repositories.Quoting;
using Xunit;

public sealed class ProductsCommandGuardTests
{
    [Fact]
    public async Task DeleteQuotingProductCommand_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new DeleteQuotingProductCommand(Guid.NewGuid());
        var productRepository = new Mock<IQuotingProductRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        productRepository.Setup(target => target.GetByIdAsync(request.Id, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new DeleteQuotingProductCommandHandler(productRepository.Object, unitOfWork.Object, NullLogger<DeleteQuotingProductCommandHandler>.Instance);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(QuotingProductErrors.NotFound, result.Error);
        productRepository.Verify(target => target.GetByIdAsync(request.Id, cancellation.Token), Times.Once);
        productRepository.VerifyNoOtherCalls();
        unitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UpdateQuotingProductCommand_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new UpdateQuotingProductCommand(
            Id: Guid.NewGuid(),
            Code: "TEST-001",
            Name: "Sample record",
            Description: "description sample",
            Unit: "unit sample",
            Price: 6.25m,
            ImageUrl: "image url sample",
            Category: "category sample",
            IsActive: true,
            GroupId: Guid.NewGuid());
        var productRepository = new Mock<IQuotingProductRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var groupRepository = new Mock<IQuotingProductGroupRepository>(MockBehavior.Strict);
        productRepository.Setup(target => target.GetByIdAsync(request.Id, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new UpdateQuotingProductCommandHandler(productRepository.Object, unitOfWork.Object, NullLogger<UpdateQuotingProductCommandHandler>.Instance, groupRepository.Object);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(QuotingProductErrors.NotFound, result.Error);
        productRepository.Verify(target => target.GetByIdAsync(request.Id, cancellation.Token), Times.Once);
        productRepository.VerifyNoOtherCalls();
        unitOfWork.VerifyNoOtherCalls();
        groupRepository.VerifyNoOtherCalls();
    }
}
