using MealPlanner.SharedKernel.Cqrs;
using MealPlanner.SharedKernel.Results;

namespace MealPlanner.Modules.Meals.Features.InviteToHousehold;

/// <summary>Invite un utilisateur (par email) à rejoindre le foyer de l'utilisateur courant.</summary>
public sealed record InviteToHouseholdCommand(string Email) : ICommand<Result>;
