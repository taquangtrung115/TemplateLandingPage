namespace OnePortal.Application.UseCases.V1.Commands.Quoting.Templates.Validators;

using FluentValidation;
using OnePortal.Contract.Services.V1.Quoting.Templates;

public sealed class UpdateQuotationTemplateCommandValidator : AbstractValidator<UpdateQuotationTemplateCommand>
{
    public UpdateQuotationTemplateCommandValidator()
    {
        RuleFor(request => request.Id).NotEmpty();
        RuleFor(request => request.Name)
            .NotEmpty().WithMessage("Tên mẫu báo giá không được để trống.")
            .MaximumLength(250).WithMessage("Tên mẫu báo giá tối đa 250 ký tự.");
        RuleFor(request => request.Description)
            .MaximumLength(1000).WithMessage("Mô tả mẫu báo giá tối đa 1000 ký tự.");
    }
}
