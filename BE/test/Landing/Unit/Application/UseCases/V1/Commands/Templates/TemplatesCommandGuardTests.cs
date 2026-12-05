namespace OnePortal.Tests.Landing.Unit.Application.UseCases.V1.Commands.Templates;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Templates;
using OnePortal.Contract.Services.V1.Templates;
using OnePortal.Domain.Abstractions.Repositories;
using OnePortal.Domain.Repositories;
using Xunit;

public sealed class TemplatesCommandGuardTests
{
    [Fact]
    public async Task DeleteTemplateCommand_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new DeleteTemplateCommand(Guid.NewGuid());
        var templateRepository = new Mock<ITemplateRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        templateRepository.Setup(target => target.GetByIdAsync(request.Id, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new DeleteTemplateCommandHandler(templateRepository.Object, unitOfWork.Object);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(TemplateErrors.NotFound, result.Error);
        templateRepository.Verify(target => target.GetByIdAsync(request.Id, cancellation.Token), Times.Once);
        templateRepository.VerifyNoOtherCalls();
        unitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UpdateTemplateCommand_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new UpdateTemplateCommand(
            Id: Guid.NewGuid(),
            Name: "Sample record",
            Slug: "sample-record",
            Description: "description sample",
            CategoryId: Guid.NewGuid(),
            Category: "category sample",
            ThumbnailUrl: "thumbnail url sample",
            PreviewUrl: "preview url sample",
            LongPreviewUrl: "long preview url sample",
            Badge: "badge sample",
            AudioUrl: "audio url sample",
            MusicTitle: "music title sample",
            DefaultConfigJson: "default config json sample",
            IsActive: true);
        var templateRepository = new Mock<ITemplateRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        templateRepository.Setup(target => target.GetByIdAsync(request.Id, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new UpdateTemplateCommandHandler(templateRepository.Object, unitOfWork.Object);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(TemplateErrors.NotFound, result.Error);
        templateRepository.Verify(target => target.GetByIdAsync(request.Id, cancellation.Token), Times.Once);
        templateRepository.VerifyNoOtherCalls();
        unitOfWork.VerifyNoOtherCalls();
    }
}
