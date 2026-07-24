using MealPlanner.SharedKernel.Cqrs;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace MealPlanner.Modules.Meals.Features.GetHousehold;

internal static class GetHouseholdEndpoint
{
    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/meals/household", HandleAsync)
            .RequireAuthorization()
            .WithName("GetHousehold")
            .WithTags("Household")
            .WithSummary("Retourne l'état du foyer : membres et invitations en attente.");
    }

    private static async Task<IResult> HandleAsync(IDispatcher dispatcher, CancellationToken cancellationToken)
    {
        var result = await dispatcher.QueryAsync(new GetHouseholdQuery(), cancellationToken);
        return Results.Ok(result.Value);
    }
}
