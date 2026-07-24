using MealPlanner.Modules.Meals.Domain;
using MealPlanner.Modules.Meals.Infrastructure;
using MealPlanner.SharedKernel.Cqrs;
using MealPlanner.SharedKernel.Identity;
using MealPlanner.SharedKernel.Results;

using Microsoft.EntityFrameworkCore;

namespace MealPlanner.Modules.Meals.Features.RespondToInvitation;

internal sealed class RespondToInvitationHandler(MealsDbContext dbContext, ICurrentUser currentUser)
    : ICommandHandler<RespondToInvitationCommand, Result>
{
    public async Task<Result> HandleAsync(RespondToInvitationCommand command, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId;

        var invitation = await dbContext.HouseholdInvitations
            .FirstOrDefaultAsync(invitation => invitation.Id == command.InvitationId, cancellationToken);

        // On ne révèle pas l'existence d'une invitation qui ne m'est pas destinée : 404.
        if (invitation is null || invitation.InvitedUserId != me)
        {
            return Result.Failure(Error.NotFound("Household.InvitationNotFound", "Invitation introuvable."));
        }

        if (invitation.Status != InvitationStatus.Pending)
        {
            return Result.Failure(Error.Conflict("Household.InvitationNotPending", "Cette invitation n'est plus en attente."));
        }

        if (!command.Accept)
        {
            invitation.Decline();
            await dbContext.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }

        // Un utilisateur appartient à au plus un foyer : il doit quitter le sien avant d'en rejoindre un autre.
        var alreadyInHousehold = await dbContext.HouseholdMembers
            .AnyAsync(member => member.UserId == me, cancellationToken);
        if (alreadyInHousehold)
        {
            return Result.Failure(Error.Conflict(
                "Household.AlreadyInHousehold",
                "Vous appartenez déjà à un foyer ; quittez-le avant d'en rejoindre un autre."));
        }

        // Rejoindre le foyer : mes recettes deviennent automatiquement partagées (union des membres).
        dbContext.HouseholdMembers.Add(new HouseholdMember(invitation.HouseholdId, me));
        invitation.Accept();
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
