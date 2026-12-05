namespace OnePortal.Tests.Tenancy.Unit.Application.UseCases.V1.Commands.Automation;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.Services.Tenancy;
using OnePortal.Application.UseCases.V1.Commands.Automation;
using OnePortal.Contract.Services.V1.Automation;
using Xunit;

public sealed class AutomationScheduleCommandHandlerTests
{
    [Theory]
    [InlineData(0, "08:30", 1, 1, 1)]
    [InlineData(1, "24:00", 1, 1, 1)]
    [InlineData(1, "08:30", 31, 1, 1)]
    [InlineData(1, "08:30", 1, 29, 1)]
    [InlineData(1, "08:30", 1, 1, 21)]
    public async Task RejectsInvalidScheduleBeforeWriting(int revision, string time, int days, int monthDay, int quantity)
    {
        var store = new Mock<IAutomationJobStore>(MockBehavior.Strict);
        var handler = new UpdateAutomationJobCommandHandler(store.Object, PlatformAdmin());
        var command = new UpdateAutomationJobCommand("attendance", revision, true, time, days, monthDay, quantity);

        var result = await handler.Handle(command, default);

        Assert.Equal("Automation.Invalid", result.Error.Code);
        store.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ParsesLocalTimeAndReportsAConcurrentScheduleChange(bool saved)
    {
        using var cancellation = new CancellationTokenSource();
        var actor = PlatformAdmin();
        var command = new UpdateAutomationJobCommand("attendance", 3, true, "08:30", 7, 14, 2);
        var store = new Mock<IAutomationJobStore>(MockBehavior.Strict);
        store.Setup(x => x.UpdateAsync(command, new TimeOnly(8, 30), actor.UserId!.Value, cancellation.Token)).ReturnsAsync(saved);

        var result = await new UpdateAutomationJobCommandHandler(store.Object, actor).Handle(command, cancellation.Token);

        if (saved) Assert.True(result.Value);
        else Assert.Equal("Automation.Conflict", result.Error.Code);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReturnsAConflictWhenTheRequestedExecutionCannotBeQueued(bool queued)
    {
        var actor = PlatformAdmin();
        var command = new RunAutomationJobCommand("attendance", new DateOnly(2027, 1, 5));
        var store = new Mock<IAutomationJobStore>(MockBehavior.Strict);
        store.Setup(x => x.QueueAsync(command, actor.UserId!.Value, default)).ReturnsAsync(queued);

        var result = await new RunAutomationJobCommandHandler(store.Object, actor).Handle(command, default);

        if (queued) Assert.True(result.Value);
        else Assert.Equal("Automation.Conflict", result.Error.Code);
    }

    private static RequestActor PlatformAdmin()
    {
        var actor = new RequestActor();
        actor.Initialize(Guid.NewGuid(), true, null);
        return actor;
    }
}
