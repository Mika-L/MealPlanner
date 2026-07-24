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

        // Le foyer est résolu à l'acceptation : si l'invitant en a déjà un, je le rejoins ; sinon on le crée
        // et on y ajoute les DEUX (invitant + invité) dans le même SaveChanges.
        var inviterHouseholdId = await dbContext.HouseholdMembers
            .Where(member => member.UserId == invitation.InvitedByUserId)
            .Select(member => (Guid?)member.HouseholdId)
            .FirstOrDefaultAsync(cancellationToken);

        if (inviterHouseholdId is { } existingHouseholdId)
        {
            dbContext.HouseholdMembers.Add(new HouseholdMember(existingHouseholdId, me));
        }
        else
        {
            var household = Household.Create();
            dbContext.Households.Add(household);
            dbContext.HouseholdMembers.Add(new HouseholdMember(household.Id, invitation.InvitedByUserId));
            dbContext.HouseholdMembers.Add(new HouseholdMember(household.Id, me));
        }

        // Rejoindre le foyer : mes recettes deviennent automatiquement partagées (union des membres).
        invitation.Accept();

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Race : une acceptation concurrente (moi ou l'invitant) a déjà inséré une appartenance —
            // l'index unique sur HouseholdMembers.UserId rejette la seconde. On renvoie un conflit propre
            // plutôt que de laisser fuiter un 500.
            return Result.Failure(Error.Conflict(
                "Household.AlreadyInHousehold",
                "Vous appartenez déjà à un foyer ; quittez-le avant d'en rejoindre un autre."));
        }

        return Result.Success();
    }
}
