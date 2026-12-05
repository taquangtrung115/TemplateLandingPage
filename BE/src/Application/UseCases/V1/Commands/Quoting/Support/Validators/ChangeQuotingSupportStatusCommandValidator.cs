namespace OnePortal.Application.UseCases.V1.Commands.Quoting.Support.Validators;
using OnePortal.Application.UseCases.V1.Quoting.Support.Helpers;
using OnePortal.Contract.Services.V1.Quoting.Support;
using FluentValidation;
public sealed class ChangeQuotingSupportStatusCommandValidator : AbstractValidator<ChangeQuotingSupportStatusCommand>
{
    public ChangeQuotingSupportStatusCommandValidator()
    {
        RuleFor(request => request.Id).NotEmpty();
        RuleFor(request => request.UserId).NotEmpty();
        RuleFor(request => request.ExpectedRevision).GreaterThanOrEqualTo(0);
        RuleFor(request => request.Status).Must(status => QuotingSupportStatusRules.TryParse(status, out _))
            .WithMessage(QuotingSupportStatusRules.Invalid.Message);
    }
}
