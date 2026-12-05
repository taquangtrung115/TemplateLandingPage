namespace OnePortal.Tests.Landing.Unit.Application.UseCases.V1.Queries.Templates;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.Templates;
using OnePortal.Contract.Services.V1.Templates;
using OnePortal.Domain.Repositories;
using Xunit;

public sealed class TemplatesQueryGuardTests
{
    [Fact]
    public async Task GetTemplateByIdQuery_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new GetTemplateByIdQuery(Guid.NewGuid(), true);
        var templateRepository = new Mock<ITemplateRepository>(MockBehavior.Strict);
        templateRepository.Setup(target => target.GetVisibleByIdAsync(request.Id, request.IncludeInactive, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new GetTemplateByIdQueryHandler(templateRepository.Object);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(TemplateErrors.NotFound, result.Error);
        templateRepository.Verify(target => target.GetVisibleByIdAsync(request.Id, request.IncludeInactive, cancellation.Token), Times.Once);
        templateRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetTemplateBySlugQuery_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new GetTemplateBySlugQuery("sample-record", true);
        var templateRepository = new Mock<ITemplateRepository>(MockBehavior.Strict);
        templateRepository.Setup(target => target.GetBySlugAsync(request.Slug, request.IncludeInactive, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new GetTemplateBySlugQueryHandler(templateRepository.Object);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(TemplateErrors.NotFound, result.Error);
        templateRepository.Verify(target => target.GetBySlugAsync(request.Slug, request.IncludeInactive, cancellation.Token), Times.Once);
        templateRepository.VerifyNoOtherCalls();
    }
}
