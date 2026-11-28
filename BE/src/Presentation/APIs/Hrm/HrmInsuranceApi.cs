namespace OnePortal.Presentation.APIs.Hrm;

using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnePortal.Contract.Services.V1.Hrm.Insurance;
using OnePortal.Presentation.Abstractions;
using OnePortal.Presentation.Authorization;

public sealed class HrmInsuranceApi : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var hrm = app.MapGroup("/api/v1/hrm").WithTags("HRM Insurance");
        var admin = hrm.MapGroup("/admin").RequireAuthorization(AuthorizationPolicies.AdminOnly);
        var me = hrm.MapGroup("/me").RequireAuthorization();

        admin.MapGet("/insurance/statutory-rules", async (ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListRulesQuery(), ct), context));

        admin.MapGet("/insurance/monthly-contributions/{periodId:guid}", async (Guid periodId, int? page, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListInsuranceContributionsQuery(periodId, page), ct), context));

        admin.MapGet("/insurance/declarations", async (int? year, int? page, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListInsuranceDeclarationsQuery(year, page), ct), context));
        admin.MapPost("/insurance/declarations", async (InsuranceDeclarationInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveDeclarationCommand(Guid.Empty, input), ct), context, StatusCodes.Status201Created));
        admin.MapPut("/insurance/declarations/{id:guid}", async (Guid id, InsuranceDeclarationInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveDeclarationCommand(id, input), ct), context));
        admin.MapPut("/insurance/declarations/{id:guid}/status", async (Guid id, DeclarationStatusInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new UpdateDeclarationStatusCommand(id, input), ct), context));
        admin.MapPost("/insurance/declarations/suggest-14days", async (SuggestDeclarationsInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SuggestInsuranceDeclarationsCommand(input.AttendancePeriodId), ct), context));

        admin.MapGet("/insurance/profiles", async (int? page, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListInsuranceProfilesQuery(false, page), ct), context));

        me.MapGet("/insurance", async (int? page, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListInsuranceProfilesQuery(true, page), ct), context));

        admin.MapPost("/insurance/statutory-rules", async (StatutoryRuleInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveRuleCommand(Guid.Empty, input), ct), context, StatusCodes.Status201Created));

        admin.MapPut("/insurance/statutory-rules/{id:guid}", async (Guid id, StatutoryRuleInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveRuleCommand(id, input), ct), context));

        admin.MapPut("/insurance/profiles/{id:guid}", async (Guid id, InsuranceProfileInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveInsuranceProfileCommand(id, input), ct), context));
    }
}
