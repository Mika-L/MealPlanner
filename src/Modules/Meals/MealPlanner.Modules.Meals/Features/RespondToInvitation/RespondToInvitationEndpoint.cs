using MealPlanner.Modules.Meals.Features;
using MealPlanner.SharedKernel.Cqrs;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace MealPlanner.Modules.Meals.Features.RespondToInvitation;

/// <summary>Corps de requête HTTP pour répondre à une invitation.</summary>
public sealed record RespondToInvitationRequest(bool Accept);

internal static class RespondToInvitationEndpoint
{
    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/meals/household/invitations/{id:guid}/respond", HandleAsync)
            .RequireAuthorization()
            .WithName("RespondToInvitation")
            .WithTags("Household")
            .WithSummary("Accepte ou refuse une invitation à rejoindre un foyer.");
    }

    private static async Task<IResult> HandleAsync(
        Guid id,
        RespondToInvitationRequest request,
        IDispatcher dispatcher,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(
            new RespondToInvitationCommand(id, request.Accept),
            cancellationToken);

        return result.IsSuccess ? Results.NoContent() : result.Error.ToProblem();
    }
}
