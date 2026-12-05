namespace OnePortal.Application.UseCases.V1.Commands.Quoting.Templates;

using Microsoft.Extensions.Logging;
using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Quoting.Templates;
using OnePortal.Domain.Abstractions.Repositories;
using OnePortal.Domain.Repositories.Quoting;

public sealed class UpdateQuotationTemplateCommandHandler : ICommandHandler<UpdateQuotationTemplateCommand>
{
    private readonly IQuotationTemplateRepository _templateRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<UpdateQuotationTemplateCommandHandler> _logger;

    public UpdateQuotationTemplateCommandHandler(
        IQuotationTemplateRepository templateRepository,
        IUnitOfWork unitOfWork,
        ILogger<UpdateQuotationTemplateCommandHandler> logger)
    {
        _templateRepository = templateRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> Handle(UpdateQuotationTemplateCommand request, CancellationToken cancellationToken)
    {
        var template = await _templateRepository.GetByIdAsync(request.Id, cancellationToken);
        if (template is null || template.IsDeleted)
        {
            return Result.Failure(QuotationTemplateErrors.NotFound);
        }

        template.UpdateInfo(request.Name, request.Description, request.IsActive ?? template.IsActive);
        _templateRepository.Update(template);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Quotation template {TemplateId} updated successfully", template.Id);

        return Result.Success();
    }
}
