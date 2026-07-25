using MealPlanner.Modules.Meals.Domain;
using MealPlanner.SharedKernel.Cqrs;
using MealPlanner.SharedKernel.Results;

namespace MealPlanner.Modules.Meals.Features.GenerateShoppingList;

/// <summary>
/// Construit la liste de courses d'un planning validé : tous les ingrédients des repas retenus,
/// dédoublonnés (casse/accents), en mettant à part ceux déjà disponibles dans le frigo.
/// </summary>
public sealed record GenerateShoppingListQuery(
    IReadOnlyList<Guid> MealIds,
    IReadOnlyList<string>? AvailableIngredients) : IQuery<Result<GenerateShoppingListResponse>>;

public sealed record GenerateShoppingListResponse(
    IReadOnlyList<ShoppingListItem> ToBuy,
    IReadOnlyList<ShoppingListItem> AlreadyAvailable);

/// <summary>
/// Une ligne de la liste, avec son rayon de magasin (déduit du nom) et les recettes du planning
/// qui utilisent l'ingrédient.
/// </summary>
public sealed record ShoppingListItem(
    string Name,
    IngredientCategory Category,
    IReadOnlyList<string> UsedBy);
