namespace OnePortal.Tests.Quoting.Unit.Application.UseCases.V1.Queries.Templates;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.Quoting.Templates;
using OnePortal.Contract.Services.V1.Quoting.Templates;
using OnePortal.Domain.Repositories.Quoting;
using Xunit;

public sealed class TemplatesQueryGuardTests
{
    [Fact]
    public async Task GetQuotationTemplateByIdQuery_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new GetQuotationTemplateByIdQuery(Guid.NewGuid());
        var templateRepository = new Mock<IQuotationTemplateRepository>(MockBehavior.Strict);
        templateRepository.Setup(target => target.GetByIdWithVersionsAsync(request.Id, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new GetQuotationTemplateByIdQueryHandler(templateRepository.Object);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(QuotationTemplateErrors.NotFound, result.Error);
        templateRepository.Verify(target => target.GetByIdWithVersionsAsync(request.Id, cancellation.Token), Times.Once);
        templateRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetQuotationTemplateVersionQuery_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new GetQuotationTemplateVersionQuery(Guid.NewGuid(), 3);
        var templateRepository = new Mock<IQuotationTemplateRepository>(MockBehavior.Strict);
        templateRepository.Setup(target => target.GetByIdWithVersionsAsync(request.TemplateId, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new GetQuotationTemplateVersionQueryHandler(templateRepository.Object);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(QuotationTemplateErrors.NotFound, result.Error);
        templateRepository.Verify(target => target.GetByIdWithVersionsAsync(request.TemplateId, cancellation.Token), Times.Once);
        templateRepository.VerifyNoOtherCalls();
    }
}
