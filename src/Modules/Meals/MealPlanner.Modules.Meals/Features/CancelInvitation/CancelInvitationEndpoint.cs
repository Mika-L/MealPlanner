using MealPlanner.Modules.Meals.Features;
using MealPlanner.SharedKernel.Cqrs;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace MealPlanner.Modules.Meals.Features.CancelInvitation;

internal static class CancelInvitationEndpoint
{
    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapDelete("/api/meals/household/invitations/{id:guid}", HandleAsync)
            .RequireAuthorization()
            .WithName("CancelInvitation")
            .WithTags("Household")
            .WithSummary("Annule une invitation en attente que l'on a envoyée.");
    }

    private static async Task<IResult> HandleAsync(
        Guid id,
        IDispatcher dispatcher,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(new CancelInvitationCommand(id), cancellationToken);
        return result.IsSuccess ? Results.NoContent() : result.Error.ToProblem();
    }
}
