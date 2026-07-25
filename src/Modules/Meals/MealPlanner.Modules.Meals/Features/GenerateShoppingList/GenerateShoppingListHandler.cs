using MealPlanner.Modules.Meals.Domain;
using MealPlanner.Modules.Meals.Infrastructure;
using MealPlanner.SharedKernel.Cqrs;
using MealPlanner.SharedKernel.Results;

using Microsoft.EntityFrameworkCore;

namespace MealPlanner.Modules.Meals.Features.GenerateShoppingList;

internal sealed class GenerateShoppingListHandler(MealsDbContext dbContext, HouseholdAccess householdAccess)
    : IQueryHandler<GenerateShoppingListQuery, Result<GenerateShoppingListResponse>>
{
    public async Task<Result<GenerateShoppingListResponse>> HandleAsync(
        GenerateShoppingListQuery query,
        CancellationToken cancellationToken)
    {
        var mealIds = query.MealIds.Distinct().ToList();

        var meals = await dbContext.Meals
            .Where(householdAccess.IsAccessible())
            .Where(meal => mealIds.Contains(meal.Id))
            .Include(meal => meal.Ingredients)
            .ToListAsync(cancellationToken);

        if (meals.Count != mealIds.Count)
        {
            return Result.Failure<GenerateShoppingListResponse>(
                Error.NotFound("ShoppingList.MealNotFound", "Une recette du planning est introuvable."));
        }

        // Le front envoie les ids dans l'ordre des jours : on le préserve pour que la première
        // graphie retenue (et l'ordre des recettes dans UsedBy) suive le planning.
        var orderedMeals = mealIds.Select(id => meals.First(meal => meal.Id == id));

        // Un même ingrédient sous plusieurs graphies (« Tomate », « tomate ») ne fait qu'une ligne :
        // on groupe sur la forme normalisée et on garde la première graphie rencontrée.
        // La liste est ensuite ordonnée comme un parcours de magasin : par rayon, puis alphabétiquement.
        var items = orderedMeals
            .SelectMany(meal => meal.Ingredients.Select(ingredient => (MealName: meal.Name, IngredientName: ingredient.Name)))
            .GroupBy(entry => SearchText.Normalize(entry.IngredientName))
            .Select(group =>
            {
                var name = group.First().IngredientName.Trim();
                return new ShoppingListItem(
                    name,
                    IngredientCategorizer.Categorize(name),
                    group.Select(entry => entry.MealName).Distinct().ToList());
            })
            .OrderBy(item => item.Category)
            .ThenBy(item => SearchText.Normalize(item.Name), StringComparer.Ordinal)
            .ToList();

        // Les ingrédients déjà au frigo ne sont pas à acheter, mais restent visibles à part :
        // l'utilisateur garde la maîtrise (le frigo déclaré peut ne pas suffire en quantité).
        var pantry = PantryMatcher.BuildPantry(query.AvailableIngredients ?? []);
        var byAvailability = items.ToLookup(item => PantryMatcher.IsCovered(item.Name, pantry));

        return Result.Success(new GenerateShoppingListResponse(
            byAvailability[false].ToList(),
            byAvailability[true].ToList()));
    }
}
