namespace OnePortal.Tests.Hrm.Unit.Application.UseCases.V1.Queries.Organization;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.Hrm.Organization;
using OnePortal.Contract.Services.V1.Hrm.Organization;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class HrmOrganizationQueryHandlerTests
{
    [Fact]
    public Task GetEmployeeQueryPreservesStoreResult()
    {
        var request = new GetEmployeeQuery(Guid.NewGuid());
        return HandlerResultAssertions.PreservesAsync<IHrmStore, EmployeeView>(
            token => target => target.GetEmployeeAsync(request.Id, token),
            (target, token) => new GetEmployeeQueryHandler(target).Handle(request, token),
            new EmployeeView(
                Id: Guid.NewGuid(),
                UserId: Guid.NewGuid(),
                EmployeeCode: "employee code sample",
                FullName: "full name sample",
                WorkEmail: "work email sample",
                PhoneNumber: "phone number sample",
                DateOfBirth: new DateOnly(2027, 1, 11),
                BranchId: Guid.NewGuid(),
                DepartmentId: Guid.NewGuid(),
                PositionId: Guid.NewGuid(),
                ManagerId: Guid.NewGuid(),
                Status: "Pending",
                HireDate: new DateOnly(2027, 1, 17),
                IsDemo: true,
                Revision: 16));
    }

    [Fact]
    public Task GetOrganizationQueryPreservesStoreResult()
    {
        var request = new GetOrganizationQuery();
        return HandlerResultAssertions.PreservesAsync<IHrmStore, OrganizationView>(
            token => target => target.GetOrganizationAsync(token),
            (target, token) => new GetOrganizationQueryHandler(target).Handle(request, token),
            new OrganizationView([], [], [], []));
    }

    [Fact]
    public Task ListDependentsQueryPreservesStoreResult()
    {
        var request = new ListDependentsQuery(Guid.NewGuid());
        return HandlerResultAssertions.PreservesAsync<IHrmStore, IReadOnlyList<DependentView>>(
            token => target => target.ListDependentsAsync(request.Id, token),
            (target, token) => new ListDependentsQueryHandler(target).Handle(request, token),
            []);
    }

    [Fact]
    public Task ListEmployeesQueryPreservesStoreResult()
    {
        var request = new ListEmployeesQuery("sample", 3, 20);
        return HandlerResultAssertions.PreservesAsync<IHrmStore, IReadOnlyList<EmployeeView>>(
            token => target => target.ListEmployeesAsync(request.Search, request.Page, request.PageSize, token),
            (target, token) => new ListEmployeesQueryHandler(target).Handle(request, token),
            []);
    }
}
