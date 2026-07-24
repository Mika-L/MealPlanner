using FluentValidation;

using MealPlanner.Modules.Meals.Features;
using MealPlanner.SharedKernel.Cqrs;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace MealPlanner.Modules.Meals.Features.InviteToHousehold;

/// <summary>Corps de requête HTTP mappé vers <see cref="InviteToHouseholdCommand"/>.</summary>
public sealed record InviteToHouseholdRequest(string Email);

internal static class InviteToHouseholdEndpoint
{
    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/meals/household/invitations", HandleAsync)
            .RequireAuthorization()
            .WithName("InviteToHousehold")
            .WithTags("Household")
            .WithSummary("Invite un utilisateur à rejoindre le foyer, par email.");
    }

    private static async Task<IResult> HandleAsync(
        InviteToHouseholdRequest request,
        IValidator<InviteToHouseholdCommand> validator,
        IDispatcher dispatcher,
        CancellationToken cancellationToken)
    {
        var command = new InviteToHouseholdCommand(request.Email);

        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return Results.ValidationProblem(validation.ToDictionary());
        }

        var result = await dispatcher.SendAsync(command, cancellationToken);

        return result.IsSuccess ? Results.NoContent() : result.Error.ToProblem();
    }
}
