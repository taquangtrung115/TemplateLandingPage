namespace OnePortal.Tests.Quoting.Unit.Application.UseCases.V1.Queries.Quotations;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.Quoting.Quotations;
using OnePortal.Contract.Services.V1.Quoting.Quotations;
using OnePortal.Domain.Repositories.Quoting;
using Xunit;

public sealed class QuotationsQueryGuardTests
{
    [Fact]
    public async Task DownloadQuotationFileQuery_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new DownloadQuotationFileQuery(Guid.NewGuid(), Guid.NewGuid());
        var quotationRepository = new Mock<IQuotationRepository>(MockBehavior.Strict);
        var storageService = new Mock<IQuotationFileStorageService>(MockBehavior.Strict);
        quotationRepository.Setup(target => target.GetByIdForReadAsync(request.QuotationId, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new DownloadQuotationFileQueryHandler(quotationRepository.Object, storageService.Object);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(QuotationErrors.NotFound, result.Error);
        quotationRepository.Verify(target => target.GetByIdForReadAsync(request.QuotationId, cancellation.Token), Times.Once);
        quotationRepository.VerifyNoOtherCalls();
        storageService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetQuotationFilesQuery_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new GetQuotationFilesQuery(Guid.NewGuid());
        var quotationRepository = new Mock<IQuotationRepository>(MockBehavior.Strict);
        quotationRepository.Setup(target => target.GetByIdForReadAsync(request.QuotationId, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new GetQuotationFilesQueryHandler(quotationRepository.Object);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(QuotationErrors.NotFound, result.Error);
        quotationRepository.Verify(target => target.GetByIdForReadAsync(request.QuotationId, cancellation.Token), Times.Once);
        quotationRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetQuotationHistoriesQuery_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new GetQuotationHistoriesQuery(Guid.NewGuid());
        var quotationRepository = new Mock<IQuotationRepository>(MockBehavior.Strict);
        quotationRepository.Setup(target => target.GetByIdForReadAsync(request.QuotationId, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new GetQuotationHistoriesQueryHandler(quotationRepository.Object);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(QuotationErrors.NotFound, result.Error);
        quotationRepository.Verify(target => target.GetByIdForReadAsync(request.QuotationId, cancellation.Token), Times.Once);
        quotationRepository.VerifyNoOtherCalls();
    }
}
