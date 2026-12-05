namespace OnePortal.Tests.Hrm.Unit.Application.UseCases.V1.Commands.Attendance;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Hrm.Attendance;
using OnePortal.Contract.Services.V1.Hrm.Attendance;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class HrmAttendanceCommandHandlerTests
{
    [Fact]
    public Task AssignShiftsCommandPreservesStoreResult()
    {
        var request = new AssignShiftsCommand(
            Input: new AssignShiftsInput(Guid.NewGuid(), null, new DateOnly(2027, 1, 7), new DateOnly(2027, 1, 8), true));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, int>(
            token => target => target.AssignShiftsAsync(request.Input, token),
            (target, token) => new AssignShiftsCommandHandler(target).Handle(request, token),
            2);
    }

    [Fact]
    public Task ConfirmTimesheetCommandPreservesStoreResult()
    {
        var request = new ConfirmTimesheetCommand(Guid.NewGuid());
        return HandlerResultAssertions.PreservesAsync<IHrmStore, bool>(
            token => target => target.ConfirmTimesheetAsync(request.Id, token),
            (target, token) => new ConfirmTimesheetCommandHandler(target).Handle(request, token),
            true);
    }

    [Fact]
    public Task CreateAttendancePeriodCommandPreservesStoreResult()
    {
        var request = new CreateAttendancePeriodCommand(new AttendancePeriodInput(new DateOnly(2027, 1, 5), 2.25m));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, Guid>(
            token => target => target.CreateAttendancePeriodAsync(request.Input, token),
            (target, token) => new CreateAttendancePeriodCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }

    [Fact]
    public Task ImportPunchesCommandPreservesStoreResult()
    {
        var request = new ImportPunchesCommand(new ImportPunchesInput(null));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, int>(
            token => target => target.ImportPunchesAsync(request.Input, token),
            (target, token) => new ImportPunchesCommandHandler(target).Handle(request, token),
            2);
    }

    [Fact]
    public Task LockAttendanceCommandPreservesStoreResult()
    {
        var request = new LockAttendanceCommand(Guid.NewGuid(), new RevisionInput(2));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, bool>(
            token => target => target.LockAttendanceAsync(request.Id, request.Input, token),
            (target, token) => new LockAttendanceCommandHandler(target).Handle(request, token),
            true);
    }

    [Fact]
    public Task RecalculateAttendanceCommandPreservesStoreResult()
    {
        var request = new RecalculateAttendanceCommand(Guid.NewGuid(), new RevisionInput(2));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, int>(
            token => target => target.RecalculateAttendanceAsync(request.Id, request.Input, token),
            (target, token) => new RecalculateAttendanceCommandHandler(target).Handle(request, token),
            2);
    }

    [Fact]
    public Task RecordGpsPunchCommandPreservesStoreResult()
    {
        var request = new RecordGpsPunchCommand(new GpsPunchInput(Guid.NewGuid(), "direction sample", 3.5, 4.5, 5.5));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, PunchView>(
            token => target => target.RecordGpsPunchAsync(request.Input, token),
            (target, token) => new RecordGpsPunchCommandHandler(target).Handle(request, token),
            new PunchView(
                Id: Guid.NewGuid(),
                WorkDate: new DateOnly(2027, 1, 6),
                PunchedAtUtc: new DateTime(2027, 1, 7, 8, 0, 0, DateTimeKind.Utc),
                Direction: "direction sample",
                Source: "source sample",
                DistanceMeters: 7));
    }

    [Fact]
    public Task SaveHolidayCommandPreservesStoreResult()
    {
        var request = new SaveHolidayCommand(Guid.NewGuid(), new HolidayInput(new DateOnly(2027, 1, 5), "Sample record", 4));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, Guid>(
            token => target => target.SaveHolidayAsync(request.Id, request.Input, token),
            (target, token) => new SaveHolidayCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }

    [Fact]
    public Task SaveShiftCommandPreservesStoreResult()
    {
        var request = new SaveShiftCommand(
            Id: Guid.NewGuid(),
            Input: new ShiftInput("TEST-001", "Sample record", new TimeOnly(10, 30), new TimeOnly(11, 30), 6, 7, true, 9));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, Guid>(
            token => target => target.SaveShiftAsync(request.Id, request.Input, token),
            (target, token) => new SaveShiftCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }
}
