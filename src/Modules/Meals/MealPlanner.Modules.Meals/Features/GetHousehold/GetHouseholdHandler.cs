using MealPlanner.Modules.Meals.Domain;
using MealPlanner.Modules.Meals.Infrastructure;
using MealPlanner.SharedKernel.Cqrs;
using MealPlanner.SharedKernel.Identity;
using MealPlanner.SharedKernel.Integration;
using MealPlanner.SharedKernel.Results;

using Microsoft.EntityFrameworkCore;

namespace MealPlanner.Modules.Meals.Features.GetHousehold;

internal sealed class GetHouseholdHandler(
    MealsDbContext dbContext,
    ICurrentUser currentUser,
    IUserDirectory userDirectory) : IQueryHandler<GetHouseholdQuery, Result<HouseholdView>>
{
    public async Task<Result<HouseholdView>> HandleAsync(GetHouseholdQuery query, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId;

        var myHouseholdId = await dbContext.HouseholdMembers
            .Where(member => member.UserId == me)
            .Select(member => (Guid?)member.HouseholdId)
            .FirstOrDefaultAsync(cancellationToken);

        // Membres du foyer (ou moi seul si je n'ai pas encore de foyer).
        var memberUserIds = myHouseholdId is { } householdId
            ? await dbContext.HouseholdMembers
                .Where(member => member.HouseholdId == householdId)
                .Select(member => member.UserId)
                .ToListAsync(cancellationToken)
            : [me];

        var incoming = await dbContext.HouseholdInvitations
            .Where(invitation => invitation.InvitedUserId == me && invitation.Status == InvitationStatus.Pending)
            .OrderBy(invitation => invitation.CreatedAt)
            .ThenBy(invitation => invitation.Id)
            .ToListAsync(cancellationToken);

        // Invitations envoyées par N'IMPORTE QUEL membre actuel de mon foyer (ou par moi seul sans foyer,
        // memberUserIds valant alors [me]) : préserve la vue « foyer » côté UI.
        var outgoing = await dbContext.HouseholdInvitations
            .Where(invitation =>
                memberUserIds.Contains(invitation.InvitedByUserId)
                && invitation.Status == InvitationStatus.Pending)
            .OrderBy(invitation => invitation.CreatedAt)
            .ThenBy(invitation => invitation.Id)
            .ToListAsync(cancellationToken);

        // Résolution des profils (membres + contreparties des invitations) en une seule passe.
        var idsToResolve = memberUserIds
            .Concat(incoming.Select(invitation => invitation.InvitedByUserId))
            .Concat(outgoing.Select(invitation => invitation.InvitedUserId))
            .Append(me)
            .Distinct()
            .ToList();

        var accounts = (await userDirectory.GetByIdsAsync(idsToResolve, cancellationToken))
            .ToDictionary(account => account.UserId);

        UserAccount Resolve(Guid userId) =>
            accounts.TryGetValue(userId, out var account) ? account : new UserAccount(userId, string.Empty, null);

        var members = memberUserIds
            .Select(userId =>
            {
                var account = Resolve(userId);
                return new HouseholdMemberView(userId, account.Email, account.DisplayName, userId == me);
            })
            .ToList();

        var incomingViews = incoming
            .Select(invitation =>
            {
                var account = Resolve(invitation.InvitedByUserId);
                return new HouseholdInvitationView(invitation.Id, account.Email, account.DisplayName);
            })
            .ToList();

        var outgoingViews = outgoing
            .Select(invitation =>
            {
                var account = Resolve(invitation.InvitedUserId);
                return new HouseholdInvitationView(invitation.Id, account.Email, account.DisplayName);
            })
            .ToList();

        return Result.Success(new HouseholdView(myHouseholdId is not null, members, incomingViews, outgoingViews));
    }
}
