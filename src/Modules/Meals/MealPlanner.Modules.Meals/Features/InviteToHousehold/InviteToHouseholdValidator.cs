using FluentValidation;

namespace MealPlanner.Modules.Meals.Features.InviteToHousehold;

internal sealed class InviteToHouseholdValidator : AbstractValidator<InviteToHouseholdCommand>
{
    public InviteToHouseholdValidator()
    {
        RuleFor(command => command.Email)
            .NotEmpty()
            .WithMessage("L'email de la personne à inviter est requis.")
            .EmailAddress()
            .WithMessage("L'email n'est pas valide.");
    }
}
