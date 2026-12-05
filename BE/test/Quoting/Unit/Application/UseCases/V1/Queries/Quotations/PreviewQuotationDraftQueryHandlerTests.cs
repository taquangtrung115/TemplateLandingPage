namespace OnePortal.Tests.Quoting.Unit.Application.UseCases.V1.Queries.Quotations;

using System.Text;
using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.Quoting.Quotations;
using OnePortal.Contract.Services.V1.Quoting.Customers;
using OnePortal.Contract.Services.V1.Quoting.Quotations;
using OnePortal.Contract.Services.V1.Quoting.Templates;
using OnePortal.Domain.Entities.Quoting;
using OnePortal.Domain.Repositories.Quoting;
using Xunit;

public sealed class PreviewQuotationDraftQueryHandlerTests
{
    [Fact]
    public async Task UnknownExplicitCustomerDoesNotFallBackToGuestPreview()
    {
        var id = Guid.NewGuid();
        var customers = new Mock<IQuotingCustomerRepository>(MockBehavior.Strict);
        customers.Setup(x => x.GetForReadAsync(id, default)).ReturnsAsync(() => null);
        var templates = new Mock<IQuotationTemplateRepository>(MockBehavior.Strict);
        var exporter = new Mock<IQuotationExportService>(MockBehavior.Strict);
        var query = new PreviewQuotationDraftQuery(new CreateQuotationCommand(CustomerId: id));

        var result = await new PreviewQuotationDraftQueryHandler(customers.Object, templates.Object, exporter.Object)
            .Handle(query, default);

        Assert.Equal(QuotingCustomerErrors.NotFound, result.Error);
        templates.VerifyNoOtherCalls();
        exporter.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(9)]
    public async Task UsesTheRequestedTemplateVersionAndRendersCalculatedDraft(int versionNumber)
    {
        using var cancellation = new CancellationTokenSource();
        var template = QuotationTemplate.Create("BASIC", "Basic", null, true);
        var version = template.AddNewVersion("Quotation", "{}", "", "[]", "{}", "{}", null, null);
        var templates = new Mock<IQuotationTemplateRepository>(MockBehavior.Strict);
        templates.Setup(x => x.GetForReadWithVersionsAsync(template.Id, cancellation.Token)).ReturnsAsync(template);
        var exporter = new Mock<IQuotationExportService>(MockBehavior.Strict);
        const string html = "<p>Báo giá thử</p>";
        if (versionNumber == version.Version)
        {
            exporter.Setup(x => x.GenerateHtmlAsync(It.Is<Quotation>(draft =>
                draft.TemplateId == template.Id && draft.TotalAmount == 216 && !draft.ShowGrandTotal),
                version, cancellation.Token)).ReturnsAsync(Encoding.UTF8.GetBytes(html));
        }
        var command = new CreateQuotationCommand(
            TemplateId: template.Id, TemplateVersion: versionNumber,
            IssueDate: new DateTime(2027, 1, 12, 0, 0, 0, DateTimeKind.Utc),
            TaxPercent: 8, ShowGrandTotal: false,
            Items: [new QuotationItemDto(ProductName: "Lamp", Quantity: 2, UnitPrice: 100)]);
        var handler = new PreviewQuotationDraftQueryHandler(Mock.Of<IQuotingCustomerRepository>(MockBehavior.Strict),
            templates.Object, exporter.Object);

        var result = await handler.Handle(new PreviewQuotationDraftQuery(command), cancellation.Token);

        if (versionNumber == version.Version) Assert.Equal(new PreviewQuotationDraftResult(html), result.Value);
        else
        {
            Assert.Equal(QuotationTemplateErrors.VersionNotFound, result.Error);
            exporter.VerifyNoOtherCalls();
        }
    }
}
