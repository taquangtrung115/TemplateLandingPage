namespace OnePortal.Tests.Quoting.Unit.Application.UseCases.V1.Commands.Templates;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Quoting.Templates;
using OnePortal.Contract.Services.V1.Quoting.Templates;
using OnePortal.Domain.Abstractions.Repositories;
using OnePortal.Domain.Repositories.Quoting;
using Xunit;

public sealed class TemplatesCommandGuardTests
{
    [Fact]
    public async Task CreateTemplateVersionCommand_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new CreateTemplateVersionCommand(
            TemplateId: Guid.NewGuid(),
            Title: "Sample title",
            SellerInfoJson: "seller info json sample",
            SalutationText: "salutation text sample",
            ColumnsConfigJson: "columns config json sample",
            PaymentTermsJson: "payment terms json sample",
            SignatureConfigJson: "signature config json sample",
            CustomCss: "custom css sample",
            UserId: Guid.NewGuid());
        var templateRepository = new Mock<IQuotationTemplateRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        templateRepository.Setup(target => target.GetByIdWithVersionsAsync(request.TemplateId, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new CreateTemplateVersionCommandHandler(templateRepository.Object, unitOfWork.Object, NullLogger<CreateTemplateVersionCommandHandler>.Instance);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(QuotationTemplateErrors.NotFound, result.Error);
        templateRepository.Verify(target => target.GetByIdWithVersionsAsync(request.TemplateId, cancellation.Token), Times.Once);
        templateRepository.VerifyNoOtherCalls();
        unitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UpdateQuotationTemplateCommand_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new UpdateQuotationTemplateCommand(Guid.NewGuid(), "Sample record", "description sample", true);
        var templateRepository = new Mock<IQuotationTemplateRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        templateRepository.Setup(target => target.GetByIdAsync(request.Id, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new UpdateQuotationTemplateCommandHandler(templateRepository.Object, unitOfWork.Object, NullLogger<UpdateQuotationTemplateCommandHandler>.Instance);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(QuotationTemplateErrors.NotFound, result.Error);
        templateRepository.Verify(target => target.GetByIdAsync(request.Id, cancellation.Token), Times.Once);
        templateRepository.VerifyNoOtherCalls();
        unitOfWork.VerifyNoOtherCalls();
    }
}
