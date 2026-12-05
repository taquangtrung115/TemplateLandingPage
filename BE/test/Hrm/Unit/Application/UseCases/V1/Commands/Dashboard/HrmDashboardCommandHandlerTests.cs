namespace OnePortal.Tests.Hrm.Unit.Application.UseCases.V1.Commands.Dashboard;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Hrm.Dashboard;
using OnePortal.Contract.Services.V1.Hrm.Dashboard;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class HrmDashboardCommandHandlerTests
{
    [Fact]
    public Task CreateAnnouncementCommandPreservesStoreResult()
    {
        var request = new CreateAnnouncementCommand(new AnnouncementInput("Sample title", "summary sample", "category sample"));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, Guid>(
            token => target => target.CreateAnnouncementAsync(request.Input, token),
            (target, token) => new CreateAnnouncementCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }

    [Fact]
    public Task CreateEventCommandPreservesStoreResult()
    {
        var request = new CreateEventCommand(
            Input: new EventInput(
                Title: "Sample title",
                Description: "description sample",
                Priority: "priority sample",
                EventDate: new DateOnly(2027, 1, 8),
                StartTime: new TimeOnly(12, 30),
                EndTime: new TimeOnly(13, 30)));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, Guid>(
            token => target => target.CreateEventAsync(request.Input, token),
            (target, token) => new CreateEventCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }
}
