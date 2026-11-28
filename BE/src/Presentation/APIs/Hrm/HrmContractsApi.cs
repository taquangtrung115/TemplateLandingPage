namespace OnePortal.Presentation.APIs.Hrm;

using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnePortal.Contract.Services.V1.Hrm.Contracts;
using OnePortal.Presentation.Abstractions;
using OnePortal.Presentation.Authorization;

public sealed class HrmContractsApi : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var hrm = app.MapGroup("/api/v1/hrm").WithTags("HRM Contracts");
        var admin = hrm.MapGroup("/admin").RequireAuthorization(AuthorizationPolicies.AdminOnly);

        admin.MapGet("/contracts", async (int? expiringDays, Guid? employeeId, int? page, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListContractsQuery(expiringDays, employeeId, page), ct), context));

        admin.MapGet("/contracts/{id:guid}/addendums", async (Guid id, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListAddendumsQuery(id), ct), context));

        admin.MapPost("/contracts", async (ContractInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveContractCommand(Guid.Empty, input), ct), context, StatusCodes.Status201Created));

        admin.MapPut("/contracts/{id:guid}", async (Guid id, ContractInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveContractCommand(id, input), ct), context));

        admin.MapPost("/contracts/{id:guid}/addendums", async (Guid id, AddendumInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new CreateAddendumCommand(id, input), ct), context, StatusCodes.Status201Created));
    }
}
