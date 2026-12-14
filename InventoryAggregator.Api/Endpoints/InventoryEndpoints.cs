using InventoryAggregator.Core.Interfaces;
using InventoryAggregator.Core.Models;
using System.Text.Json;

namespace InventoryAggregator.Api.Endpoints;

public static class InventoryEndpoints
{
    public static IEndpointRouteBuilder MapInventoryEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/inventory/summary", GetSummary)
            .WithName("GetInventorySummary")
            .WithTags("Inventory")
            .Produces<AggregatedInventoryResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .ProducesProblem(StatusCodes.Status504GatewayTimeout);

        return app;
    }

    private static async Task<IResult> GetSummary(
        IInventoryAggregationService aggregationService,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var logger = loggerFactory.CreateLogger("InventoryAggregator.Api.Endpoints.InventoryEndpoints");

        try
        {
            var summary = await aggregationService.GetAggregatedInventoryAsync(cancellationToken);
            return Results.Ok(summary);
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "Upstream inventory API returned malformed JSON.");
            return Results.Problem(
                title: "Upstream inventory data error",
                detail: "The upstream inventory API returned malformed JSON.",
                statusCode: StatusCodes.Status502BadGateway);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Upstream inventory service request failed.");
            return Results.Problem(
                title: "Upstream inventory service failure",
                detail: ex.Message,
                statusCode: StatusCodes.Status502BadGateway);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Upstream inventory service request timed out.");
            return Results.Problem(
                title: "Upstream inventory service timed out",
                detail: "The upstream inventory API did not respond within the allowed timeout.",
                statusCode: StatusCodes.Status504GatewayTimeout);
        }
        catch (InvalidOperationException ex)
        {
            logger.LogError(ex, "Upstream inventory payload validation failed.");
            return Results.Problem(
                title: "Upstream inventory data error",
                detail: ex.Message,
                statusCode: StatusCodes.Status502BadGateway);
        }
    }
}
