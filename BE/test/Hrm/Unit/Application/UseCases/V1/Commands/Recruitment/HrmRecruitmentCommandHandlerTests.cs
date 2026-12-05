namespace OnePortal.Tests.Hrm.Unit.Application.UseCases.V1.Commands.Recruitment;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Hrm.Recruitment;
using OnePortal.Contract.Services.V1.Hrm.Recruitment;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class HrmRecruitmentCommandHandlerTests
{
    [Fact]
    public Task ApplyForJobCommandPreservesStoreResult()
    {
        var request = new ApplyForJobCommand(
            Input: new CandidateInput(
                Slug: "sample-record",
                FullName: "full name sample",
                Email: "guest@example.test",
                Phone: "0912345678",
                ResumeUrl: "resume url sample",
                CoverLetter: "cover letter sample"));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, Guid>(
            token => target => target.ApplyForJobAsync(request.Input, token),
            (target, token) => new ApplyForJobCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }

    [Fact]
    public Task HireCandidateCommandPreservesStoreResult()
    {
        var request = new HireCandidateCommand(
            Id: Guid.NewGuid(),
            Input: new HireInput(
                EmployeeCode: "employee code sample",
                PositionId: Guid.NewGuid(),
                HireDate: new DateOnly(2027, 1, 7),
                ProbationSalary: 4.25m,
                ExpectedRevision: 6,
                ProbationEndDate: new DateOnly(2027, 1, 10)));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, Guid>(
            token => target => target.HireCandidateAsync(request.Id, request.Input, token),
            (target, token) => new HireCandidateCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }

    [Fact]
    public Task SaveJobCommandPreservesStoreResult()
    {
        var request = new SaveJobCommand(
            Id: Guid.NewGuid(),
            Input: new JobInput(
                Slug: "sample-record",
                Title: "Sample title",
                Description: "description sample",
                DepartmentId: Guid.NewGuid(),
                BranchId: Guid.NewGuid(),
                Deadline: new DateOnly(2027, 1, 10),
                Status: "Pending",
                ExpectedRevision: 9));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, Guid>(
            token => target => target.SaveJobAsync(request.Id, request.Input, token),
            (target, token) => new SaveJobCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }

    [Fact]
    public Task SetCandidateStageCommandPreservesStoreResult()
    {
        var request = new SetCandidateStageCommand(
            Id: Guid.NewGuid(),
            Input: new CandidateStageInput("stage sample", new DateTimeOffset(2027, 1, 6, 8, 0, 0, TimeSpan.Zero), 4));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, bool>(
            token => target => target.SetCandidateStageAsync(request.Id, request.Input, token),
            (target, token) => new SetCandidateStageCommandHandler(target).Handle(request, token),
            true);
    }
}
