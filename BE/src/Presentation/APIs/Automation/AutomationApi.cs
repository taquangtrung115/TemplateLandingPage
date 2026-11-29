namespace OnePortal.Presentation.APIs.Automation;

using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnePortal.Contract.Services.V1.Automation;
using OnePortal.Presentation.Abstractions;

public sealed class AutomationApi : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/platform/automation/jobs").RequireAuthorization("PlatformAdmin");
        group.MapGet("", async (ISender sender, HttpContext context, CancellationToken cancellationToken) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var result = await sender.Send(new ListAutomationJobsQuery(), cancellationToken);
            return result.IsSuccess ? Results.Ok(result) : Results.Json(new { error = result.Error }, statusCode: 403);
        });
        group.MapPut("/{key}", async (string key, UpdateAutomationJobCommand request, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(request with { Key = key }, cancellationToken);
            if (result.IsSuccess) return Results.Ok(result);
            return Results.Json(new { error = result.Error }, statusCode: result.Error.Code switch
            {
                "Automation.Conflict" => 409,
                "Automation.Invalid" => 400,
                _ => 403,
            });
        });
        group.MapPost("/{key}/runs", async (string key, DateOnly? workDay, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new RunAutomationJobCommand(key, workDay), cancellationToken);
            return result.IsSuccess ? Results.Json(result, statusCode: 202) :
                Results.Json(new { error = result.Error }, statusCode: result.Error.Code == "Automation.Conflict" ? 409 : 403);
        });
    }
}
