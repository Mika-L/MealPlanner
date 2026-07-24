using MealPlanner.SharedKernel.Cqrs;
using MealPlanner.SharedKernel.Results;

namespace MealPlanner.Modules.Meals.Features.RespondToInvitation;

/// <summary>Réponse de l'utilisateur courant à une invitation reçue : rejoindre le foyer ou refuser.</summary>
public sealed record RespondToInvitationCommand(Guid InvitationId, bool Accept) : ICommand<Result>;
