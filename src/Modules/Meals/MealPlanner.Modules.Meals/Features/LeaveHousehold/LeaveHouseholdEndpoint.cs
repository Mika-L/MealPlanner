using MealPlanner.Modules.Meals.Features;
using MealPlanner.SharedKernel.Cqrs;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace MealPlanner.Modules.Meals.Features.LeaveHousehold;

internal static class LeaveHouseholdEndpoint
{
    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/meals/household/leave", HandleAsync)
            .RequireAuthorization()
            .WithName("LeaveHousehold")
            .WithTags("Household")
            .WithSummary("Quitte son foyer ; les recettes redeviennent privées.");
    }

    private static async Task<IResult> HandleAsync(IDispatcher dispatcher, CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(new LeaveHouseholdCommand(), cancellationToken);
        return result.IsSuccess ? Results.NoContent() : result.Error.ToProblem();
    }
}
