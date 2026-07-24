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
            // Compromis assumé : renvoyer NotFound sur un email inconnu révèle qu'un email n'est PAS
            // enregistré (énumération d'emails). Acceptable ici : application familiale à petite échelle,
            // utilisateurs authentifiés, et le retour guide l'invitant qui se serait trompé d'adresse.
            return Result.Failure(Error.NotFound("Household.UserNotFound", "Aucun utilisateur ne correspond à cet email."));
        }

        if (invitee.UserId == me)
        {
            return Result.Failure(Error.Validation("Household.SelfInvite", "Vous ne pouvez pas vous inviter vous-même."));
        }

        // L'invité ne doit appartenir à aucun foyer (n'importe lequel) : rejoindre suppose de partir d'un
        // carnet privé. Le foyer de l'invitant, lui, n'est plus requis ici — il est résolu/créé à l'acceptation.
        var inviteeHasHousehold = await dbContext.HouseholdMembers
            .AnyAsync(member => member.UserId == invitee.UserId, cancellationToken);
        if (inviteeHasHousehold)
        {
            return Result.Failure(Error.Conflict("Household.AlreadyMember", "Cette personne appartient déjà à un foyer."));
        }

        var alreadyPending = await dbContext.HouseholdInvitations
            .AnyAsync(
                invitation => invitation.InvitedByUserId == me
                    && invitation.InvitedUserId == invitee.UserId
                    && invitation.Status == InvitationStatus.Pending,
                cancellationToken);
        if (alreadyPending)
        {
            return Result.Failure(Error.Conflict("Household.InvitationPending", "Une invitation est déjà en attente pour cette personne."));
        }

        dbContext.HouseholdInvitations.Add(new HouseholdInvitation(me, invitee.UserId));

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Deux POST concurrents ont passé le check ci-dessus : l'index unique filtré
            // (InvitedByUserId, InvitedUserId) WHERE Status = Pending rejette la seconde insertion.
            return Result.Failure(Error.Conflict("Household.InvitationPending", "Une invitation est déjà en attente pour cette personne."));
        }

        return Result.Success();
    }
}
