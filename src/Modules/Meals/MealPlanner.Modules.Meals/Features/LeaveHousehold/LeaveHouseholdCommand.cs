using MealPlanner.SharedKernel.Cqrs;
using MealPlanner.SharedKernel.Results;

namespace MealPlanner.Modules.Meals.Features.LeaveHousehold;

/// <summary>Fait quitter son foyer à l'utilisateur courant. Ses recettes redeviennent privées.</summary>
public sealed record LeaveHouseholdCommand : ICommand<Result>;
