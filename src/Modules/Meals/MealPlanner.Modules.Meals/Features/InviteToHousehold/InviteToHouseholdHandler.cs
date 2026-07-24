using MealPlanner.Modules.Meals.Domain;
using MealPlanner.Modules.Meals.Infrastructure;
using MealPlanner.SharedKernel.Cqrs;
using MealPlanner.SharedKernel.Identity;
using MealPlanner.SharedKernel.Integration;
using MealPlanner.SharedKernel.Results;

using Microsoft.EntityFrameworkCore;

namespace MealPlanner.Modules.Meals.Features.InviteToHousehold;

internal sealed class InviteToHouseholdHandler(
    MealsDbContext dbContext,
    ICurrentUser currentUser,
    IUserDirectory userDirectory) : ICommandHandler<InviteToHouseholdCommand, Result>
{
    public async Task<Result> HandleAsync(InviteToHouseholdCommand command, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId;

        var invitee = await userDirectory.FindByEmailAsync(command.Email.Trim(), cancellationToken);
        if (invitee is null)
        {
            return Result.Failure(Error.NotFound("Household.UserNotFound", "Aucun utilisateur ne correspond à cet email."));
        }

        if (invitee.UserId == me)
        {
            return Result.Failure(Error.Validation("Household.SelfInvite", "Vous ne pouvez pas vous inviter vous-même."));
        }

        var inviteeHasHousehold = await dbContext.HouseholdMembers
            .AnyAsync(member => member.UserId == invitee.UserId, cancellationToken);
        if (inviteeHasHousehold)
        {
            return Result.Failure(Error.Conflict("Household.AlreadyMember", "Cette personne appartient déjà à un foyer."));
        }

        // Je dois avoir un foyer pour inviter : on le crée à la volée à la première invitation.
        var householdId = await dbContext.HouseholdMembers
            .Where(member => member.UserId == me)
            .Select(member => (Guid?)member.HouseholdId)
            .FirstOrDefaultAsync(cancellationToken);

        if (householdId is null)
        {
            var household = Household.Create();
            dbContext.Households.Add(household);
            dbContext.HouseholdMembers.Add(new HouseholdMember(household.Id, me));
            householdId = household.Id;
        }

        var alreadyPending = await dbContext.HouseholdInvitations
            .AnyAsync(
                invitation => invitation.HouseholdId == householdId
                    && invitation.InvitedUserId == invitee.UserId
                    && invitation.Status == InvitationStatus.Pending,
                cancellationToken);
        if (alreadyPending)
        {
            return Result.Failure(Error.Conflict("Household.InvitationPending", "Une invitation est déjà en attente pour cette personne."));
        }

        dbContext.HouseholdInvitations.Add(new HouseholdInvitation(householdId.Value, invitee.UserId, me));
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
