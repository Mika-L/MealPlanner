using FluentValidation;

using MealPlanner.SharedKernel.Cqrs;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace MealPlanner.Modules.Meals.Features.GenerateShoppingList;

/// <summary>Corps de requête HTTP mappé vers <see cref="GenerateShoppingListQuery"/>.</summary>
public sealed record GenerateShoppingListRequest(
    IReadOnlyList<Guid>? MealIds,
    IReadOnlyList<string>? AvailableIngredients);

internal static class GenerateShoppingListEndpoint
{
    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/meals/shopping-list", HandleAsync)
            .RequireAuthorization()
            .WithName("GenerateShoppingList")
            .WithTags("Meals")
            .WithSummary("Construit la liste de courses des repas retenus du planning.");
    }

    private static async Task<IResult> HandleAsync(
        GenerateShoppingListRequest request,
        IValidator<GenerateShoppingListQuery> validator,
        IDispatcher dispatcher,
        CancellationToken cancellationToken)
    {
        var query = new GenerateShoppingListQuery(
            request.MealIds ?? [],
            request.AvailableIngredients);

        var validation = await validator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return Results.ValidationProblem(validation.ToDictionary());
        }

        var result = await dispatcher.QueryAsync(query, cancellationToken);

        return result.IsSuccess ? Results.Ok(result.Value) : result.Error.ToProblem();
    }
}
