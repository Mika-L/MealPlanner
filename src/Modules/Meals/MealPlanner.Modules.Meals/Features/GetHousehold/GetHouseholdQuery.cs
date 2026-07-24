using MealPlanner.SharedKernel.Cqrs;
using MealPlanner.SharedKernel.Results;

namespace MealPlanner.Modules.Meals.Features.GetHousehold;

/// <summary>État du foyer de l'utilisateur courant : membres et invitations en attente (reçues/envoyées).</summary>
public sealed record GetHouseholdQuery : IQuery<Result<HouseholdView>>;

/// <summary>
/// Vue du foyer. <see cref="HasHousehold"/> est faux tant que l'utilisateur ne partage avec personne ;
/// dans ce cas <see cref="Members"/> ne contient que lui-même (<c>[moi]</c>) et
/// <see cref="OutgoingInvitations"/> ses propres invitations en attente.
/// </summary>
public sealed record HouseholdView(
    bool HasHousehold,
    IReadOnlyList<HouseholdMemberView> Members,
    IReadOnlyList<HouseholdInvitationView> IncomingInvitations,
    IReadOnlyList<HouseholdInvitationView> OutgoingInvitations);

/// <summary>Membre du foyer. <see cref="IsMe"/> distingue l'utilisateur courant.</summary>
public sealed record HouseholdMemberView(Guid UserId, string Email, string? DisplayName, bool IsMe);

/// <summary>Invitation en attente. L'email/displayName désigne l'autre partie (l'invitant pour une
/// invitation reçue, l'invité pour une invitation envoyée).</summary>
public sealed record HouseholdInvitationView(Guid Id, string Email, string? DisplayName);
