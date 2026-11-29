namespace OnePortal.Application.UseCases.V1.Commands.Quoting.Quotations;

using Microsoft.Extensions.Logging;
using System.Text.Json;
using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Quoting.Quotations;
using OnePortal.Domain.Abstractions.Repositories;
using OnePortal.Domain.Repositories.Quoting;

public sealed class ChangeQuotationStatusCommandHandler : ICommandHandler<ChangeQuotationStatusCommand>
{
    private readonly IQuotationRepository _quotationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<ChangeQuotationStatusCommandHandler> _logger;

    public ChangeQuotationStatusCommandHandler(
        IQuotationRepository quotationRepository,
        IUnitOfWork unitOfWork,
        ILogger<ChangeQuotationStatusCommandHandler> logger)
    {
        _quotationRepository = quotationRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> Handle(ChangeQuotationStatusCommand request, CancellationToken cancellationToken)
    {
        var quotation = await _quotationRepository.GetByIdWithDetailsAsync(request.Id, cancellationToken);
        if (quotation is null || quotation.IsDeleted)
        {
            return Result.Failure(QuotationErrors.NotFound);
        }

        var target = new[] { "Draft", "Sent", "Approved", "Rejected", "Cancelled" }
            .FirstOrDefault(status => string.Equals(status, request.Status?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (target is null)
            return Result.Failure(QuotationErrors.InvalidStatus);
        if (quotation.Status == target) return Result.Success();
        if ((quotation.Status, target) is not (("Draft", "Sent" or "Cancelled") or ("Sent", "Approved" or "Rejected" or "Cancelled")))
            return Result.Failure(QuotationErrors.InvalidTransition);

        var snapshot = target == "Sent" ? JsonSerializer.Serialize(new
        {
            quotation.QuotationNumber, quotation.CustomerName, quotation.CustomerContactPerson, quotation.CustomerEmail,
            quotation.TemplateId, quotation.TemplateVersion, quotation.IssueDate, quotation.ValidUntil,
            quotation.SubTotal, quotation.DiscountPercent, quotation.DiscountAmount, quotation.TaxPercent,
            quotation.TaxAmount, quotation.TotalAmount, quotation.Notes, quotation.ShowDiscount,
            quotation.ShowQuantity, quotation.ShowSubTotal, quotation.ShowGrandTotal, quotation.Items
        }) : null;
        quotation.ChangeStatus(target, request.UserId, request.Reason, snapshot);
        _quotationRepository.Update(quotation);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Quotation {QuotationNumber} status changed to {Status}", quotation.QuotationNumber, quotation.Status);

        return Result.Success();
    }
}
