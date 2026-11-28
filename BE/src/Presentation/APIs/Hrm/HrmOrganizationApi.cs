namespace OnePortal.Presentation.APIs.Hrm;

using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnePortal.Contract.Services.V1.Hrm.Organization;
using OnePortal.Presentation.Abstractions;
using OnePortal.Presentation.Authorization;

public sealed class HrmOrganizationApi : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var hrm = app.MapGroup("/api/v1/hrm").WithTags("HRM Organization");
        var admin = hrm.MapGroup("/admin").RequireAuthorization(AuthorizationPolicies.AdminOnly);

        admin.MapGet("/org", async (ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new GetOrganizationQuery(), ct), context));

        admin.MapGet("/employees", async (string? search, int? page, int? pageSize, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListEmployeesQuery(search, page, pageSize), ct), context));

        admin.MapGet("/employees/{id:guid}", async (Guid id, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new GetEmployeeQuery(id), ct), context));

        admin.MapGet("/employees/{id:guid}/dependents", async (Guid id, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListDependentsQuery(id), ct), context));

        admin.MapPost("/org/branches", async (BranchInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveBranchCommand(Guid.Empty, input), ct), context, StatusCodes.Status201Created));

        admin.MapPut("/org/branches/{id:guid}", async (Guid id, BranchInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveBranchCommand(id, input), ct), context));

        admin.MapPost("/org/departments", async (DepartmentInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveDepartmentCommand(Guid.Empty, input), ct), context, StatusCodes.Status201Created));

        admin.MapPut("/org/departments/{id:guid}", async (Guid id, DepartmentInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveDepartmentCommand(id, input), ct), context));

        admin.MapPost("/org/positions", async (PositionInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SavePositionCommand(Guid.Empty, input), ct), context, StatusCodes.Status201Created));

        admin.MapPut("/org/positions/{id:guid}", async (Guid id, PositionInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SavePositionCommand(id, input), ct), context));

        admin.MapPost("/employees", async (EmployeeInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveEmployeeCommand(Guid.Empty, input), ct), context, StatusCodes.Status201Created));

        admin.MapPut("/employees/{id:guid}", async (Guid id, EmployeeInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveEmployeeCommand(id, input), ct), context));

        admin.MapPost("/employees/{id:guid}/dependents", async (Guid id, DependentInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new CreateDependentCommand(id, input), ct), context, StatusCodes.Status201Created));
    }
}
