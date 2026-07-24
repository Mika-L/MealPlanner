using MealPlanner.Modules.Meals.Infrastructure;
using MealPlanner.SharedKernel.Cqrs;
using MealPlanner.SharedKernel.Identity;
using MealPlanner.SharedKernel.Results;

using Microsoft.EntityFrameworkCore;

namespace MealPlanner.Modules.Meals.Features.LeaveHousehold;

internal sealed class LeaveHouseholdHandler(MealsDbContext dbContext, ICurrentUser currentUser)
    : ICommandHandler<LeaveHouseholdCommand, Result>
{
    public async Task<Result> HandleAsync(LeaveHouseholdCommand command, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId;

        var membership = await dbContext.HouseholdMembers
            .FirstOrDefaultAsync(member => member.UserId == me, cancellationToken);

        if (membership is null)
        {
            return Result.Failure(Error.Conflict("Household.NotInHousehold", "Vous n'appartenez à aucun foyer."));
        }

        var householdId = membership.HouseholdId;
        dbContext.HouseholdMembers.Remove(membership);

        // Foyer vide après mon départ : on le supprime. Les invitations ne référencent plus le foyer (elles
        // sont inter-utilisateurs) : rien ne tombe en cascade, et un foyer resté orphelin — cas d'un double
        // départ simultané où chacun voit encore l'autre et n'ose pas supprimer — est inoffensif puisque
        // plus aucune ligne (membre ou invitation) ne pointe dessus.
        var othersRemain = await dbContext.HouseholdMembers
            .AnyAsync(member => member.HouseholdId == householdId && member.UserId != me, cancellationToken);
        if (!othersRemain)
        {
            var household = await dbContext.Households
                .FirstOrDefaultAsync(household => household.Id == householdId, cancellationToken);
            if (household is not null)
            {
                dbContext.Households.Remove(household);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
