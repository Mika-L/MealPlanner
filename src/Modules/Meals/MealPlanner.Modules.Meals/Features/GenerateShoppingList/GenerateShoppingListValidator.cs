using FluentValidation;

namespace MealPlanner.Modules.Meals.Features.GenerateShoppingList;

internal sealed class GenerateShoppingListValidator : AbstractValidator<GenerateShoppingListQuery>
{
    public GenerateShoppingListValidator()
    {
        RuleFor(query => query.MealIds)
            .NotEmpty()
            .WithMessage("Au moins un repas est requis pour construire la liste de courses.");

        // Aligné sur la génération d'idées : un planning ne dépasse jamais 30 jours.
        RuleFor(query => query.MealIds)
            .Must(mealIds => mealIds.Count <= 30)
            .WithMessage("La liste de courses est limitée à 30 repas.");

        RuleForEach(query => query.MealIds)
            .NotEmpty()
            .WithMessage("Identifiant de repas invalide.");
    }
}
