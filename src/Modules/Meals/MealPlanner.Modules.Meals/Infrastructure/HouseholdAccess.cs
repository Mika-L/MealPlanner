using MealPlanner.SharedKernel.Identity;

using Microsoft.EntityFrameworkCore;

namespace MealPlanner.Modules.Meals.Infrastructure;

/// <summary>
/// Résout les identifiants de propriétaires dont l'utilisateur courant peut voir et éditer les recettes :
/// tous les membres de son foyer, ou lui seul s'il n'appartient à aucun foyer. Centralise l'élargissement
/// du scoping <c>OwnerId</c> — le scoping vit dans chaque handler (pas de query filter EF global), ce
/// helper évite la dérive d'un handler à l'autre.
/// </summary>
internal sealed class HouseholdAccess(MealsDbContext dbContext, ICurrentUser currentUser)
{
    public async Task<IReadOnlyList<Guid>> GetAccessibleOwnerIdsAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var householdId = await dbContext.HouseholdMembers
            .Where(member => member.UserId == userId)
            .Select(member => (Guid?)member.HouseholdId)
            .FirstOrDefaultAsync(cancellationToken);

        // Sans foyer : l'utilisateur ne voit que ses propres recettes (comportement historique).
        if (householdId is null)
        {
            return [userId];
        }

        return await dbContext.HouseholdMembers
            .Where(member => member.HouseholdId == householdId)
            .Select(member => member.UserId)
            .ToListAsync(cancellationToken);
    }
}
