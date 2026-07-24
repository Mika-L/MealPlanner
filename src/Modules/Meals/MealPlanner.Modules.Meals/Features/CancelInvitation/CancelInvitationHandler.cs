using MealPlanner.Modules.Meals.Domain;
using MealPlanner.Modules.Meals.Infrastructure;
using MealPlanner.SharedKernel.Cqrs;
using MealPlanner.SharedKernel.Identity;
using MealPlanner.SharedKernel.Results;

using Microsoft.EntityFrameworkCore;

namespace MealPlanner.Modules.Meals.Features.CancelInvitation;

internal sealed class CancelInvitationHandler(MealsDbContext dbContext, ICurrentUser currentUser)
    : ICommandHandler<CancelInvitationCommand, Result>
{
    public async Task<Result> HandleAsync(CancelInvitationCommand command, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId;

        var invitation = await dbContext.HouseholdInvitations
            .FirstOrDefaultAsync(invitation => invitation.Id == command.InvitationId, cancellationToken);

        // Seul l'expéditeur peut annuler ; on ne révèle pas les autres invitations : 404.
        if (invitation is null || invitation.InvitedByUserId != me)
        {
            return Result.Failure(Error.NotFound("Household.InvitationNotFound", "Invitation introuvable."));
        }

        if (invitation.Status != InvitationStatus.Pending)
        {
            return Result.Failure(Error.Conflict("Household.InvitationNotPending", "Cette invitation n'est plus en attente."));
        }

        invitation.Cancel();
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
