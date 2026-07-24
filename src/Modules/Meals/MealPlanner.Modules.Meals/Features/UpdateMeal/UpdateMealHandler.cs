using MealPlanner.Modules.Meals.Domain;
using MealPlanner.Modules.Meals.Infrastructure;
using MealPlanner.SharedKernel.Cqrs;
using MealPlanner.SharedKernel.Results;

using Microsoft.EntityFrameworkCore;

namespace MealPlanner.Modules.Meals.Features.UpdateMeal;

internal sealed class UpdateMealHandler(MealsDbContext dbContext, HouseholdAccess householdAccess)
    : ICommandHandler<UpdateMealCommand, Result>
{
    public async Task<Result> HandleAsync(UpdateMealCommand command, CancellationToken cancellationToken)
    {
        // Édition partagée : on peut modifier n'importe quelle recette du foyer (sinon 404).
        var ownerIds = await householdAccess.GetAccessibleOwnerIdsAsync(cancellationToken);
        var meal = await dbContext.Meals
            .Include(meal => meal.Ingredients)
            .FirstOrDefaultAsync(
                meal => meal.Id == command.Id && ownerIds.Contains(meal.OwnerId),
                cancellationToken);

        if (meal is null)
        {
            return Result.Failure(Error.NotFound("Meal.NotFound", "Recette introuvable."));
        }

        meal.Update(
            command.Name,
            command.Description,
            FlagEnum.Combine(command.Seasons),
            FlagEnum.Combine(command.Styles),
            command.PrepTimeMinutes);

        meal.ReplaceIngredients(command.Ingredients);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
