using System.Linq.Expressions;

using MealPlanner.Modules.Meals.Domain;
using MealPlanner.SharedKernel.Identity;

namespace MealPlanner.Modules.Meals.Infrastructure;

/// <summary>
/// Centralise l'élargissement du scoping <c>OwnerId</c> : un membre voit et édite les recettes de tous les
/// membres de son foyer, ou les siennes seules s'il n'appartient à aucun foyer. Le scoping vit dans chaque
/// handler (pas de query filter EF global) ; ce helper évite la dérive d'un handler à l'autre.
///
/// Expose un <b>prédicat composable</b> (et non une liste matérialisée) : une seule traduction SQL, un seul
/// round-trip. <see cref="IsAccessible"/> se branche directement dans un <c>Where</c> sur les recettes et se
/// traduit en <c>OwnerId = @me OR EXISTS(... co-membres ...)</c>.
/// </summary>
internal sealed class HouseholdAccess(MealsDbContext dbContext, ICurrentUser currentUser)
{
    /// <summary>
    /// Prédicat « cette recette m'est accessible » : je la possède, ou son propriétaire partage un foyer
    /// avec moi. La branche <c>meal.OwnerId == me</c> couvre naturellement le cas « sans foyer » (aucune
    /// ligne <c>HouseholdMember</c> pour moi → seules mes recettes matchent).
    /// </summary>
    public Expression<Func<Meal, bool>> IsAccessible()
    {
        var me = currentUser.UserId;

        return meal => meal.OwnerId == me
            || dbContext.HouseholdMembers.Any(mine =>
                mine.UserId == me
                && dbContext.HouseholdMembers.Any(theirs =>
                    theirs.HouseholdId == mine.HouseholdId && theirs.UserId == meal.OwnerId));
    }
}
