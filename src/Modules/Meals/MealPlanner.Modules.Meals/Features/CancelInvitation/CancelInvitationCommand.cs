using MealPlanner.SharedKernel.Cqrs;
using MealPlanner.SharedKernel.Results;

namespace MealPlanner.Modules.Meals.Features.CancelInvitation;

/// <summary>Annule une invitation en attente que l'utilisateur courant a envoyée.</summary>
public sealed record CancelInvitationCommand(Guid InvitationId) : ICommand<Result>;
