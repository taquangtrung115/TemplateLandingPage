namespace OnePortal.Tests.Hrm.Unit.Application.UseCases.V1.Commands.Insurance;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Hrm.Insurance;
using OnePortal.Contract.Services.V1.Hrm.Insurance;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class HrmInsuranceCommandHandlerTests
{
    [Fact]
    public Task SaveDeclarationCommandPreservesStoreResult()
    {
        var request = new SaveDeclarationCommand(
            Id: Guid.NewGuid(),
            Input: new InsuranceDeclarationInput(
                EmployeeId: Guid.NewGuid(),
                EffectiveDate: new DateOnly(2027, 1, 6),
                Action: "Confirm",
                OldSalary: 4.25m,
                NewSalary: 5.25m,
                Reason: "reason sample",
                ExpectedRevision: 8));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, Guid>(
            token => target => target.SaveDeclarationAsync(request.Id, request.Input, token),
            (target, token) => new SaveDeclarationCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }

    [Fact]
    public Task SaveInsuranceProfileCommandPreservesStoreResult()
    {
        var request = new SaveInsuranceProfileCommand(
            Id: Guid.NewGuid(),
            Input: new InsuranceProfileInput(
                SocialInsuranceCode: "social insurance code sample",
                HealthCardNumber: "health card number sample",
                MedicalFacility: "medical facility sample",
                Status: "Pending",
                ExpectedRevision: 6));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, bool>(
            token => target => target.SaveInsuranceProfileAsync(request.Id, request.Input, token),
            (target, token) => new SaveInsuranceProfileCommandHandler(target).Handle(request, token),
            true);
    }

    [Fact]
    public Task SaveRuleCommandPreservesStoreResult()
    {
        var request = new SaveRuleCommand(
            Id: Guid.NewGuid(),
            Input: new StatutoryRuleInput(
                Name: "Sample record",
                EffectiveFrom: new DateOnly(2027, 1, 6),
                ReferenceWage: 3.25m,
                MinWage1: 4.25m,
                MinWage2: 5.25m,
                MinWage3: 6.25m,
                MinWage4: 7.25m,
                PersonalDeduction: 8.25m,
                DependentDeduction: 9.25m,
                FlatTaxThreshold: 10.25m,
                EmployeeSocialRate: 11.25m,
                EmployeeHealthRate: 12.25m,
                EmployeeUnemploymentRate: 13.25m,
                EmployerSocialRate: 14.25m,
                EmployerHealthRate: 15.25m,
                EmployerUnemploymentRate: 16.25m,
                UnionRate: 17.25m,
                Brackets: null,
                ExpectedRevision: 20));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, Guid>(
            token => target => target.SaveRuleAsync(request.Id, request.Input, token),
            (target, token) => new SaveRuleCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }

    [Fact]
    public Task SuggestInsuranceDeclarationsCommandPreservesStoreResult()
    {
        var request = new SuggestInsuranceDeclarationsCommand(Guid.NewGuid());
        return HandlerResultAssertions.PreservesAsync<IHrmStore, int>(
            token => target => target.SuggestInsuranceDeclarationsAsync(request.AttendancePeriodId, token),
            (target, token) => new SuggestInsuranceDeclarationsCommandHandler(target).Handle(request, token),
            2);
    }

    [Fact]
    public Task UpdateDeclarationStatusCommandPreservesStoreResult()
    {
        var request = new UpdateDeclarationStatusCommand(Guid.NewGuid(), new DeclarationStatusInput("Pending", 3));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, bool>(
            token => target => target.UpdateDeclarationStatusAsync(request.Id, request.Input, token),
            (target, token) => new UpdateDeclarationStatusCommandHandler(target).Handle(request, token),
            true);
    }
}
