using MealPlanner.Modules.Meals.Features.InviteToHousehold;

namespace MealPlanner.Modules.Meals.UnitTests.Features.InviteToHousehold;

public sealed class InviteToHouseholdValidatorTests
{
    private readonly InviteToHouseholdValidator _validator = new();

    [Fact]
    public void Should_accept_a_valid_email()
    {
        var result = _validator.Validate(new InviteToHouseholdCommand("parent@exemple.fr"));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Should_reject_an_empty_email()
    {
        var result = _validator.Validate(new InviteToHouseholdCommand(""));

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Should_reject_a_malformed_email()
    {
        var result = _validator.Validate(new InviteToHouseholdCommand("pas-un-email"));

        result.IsValid.Should().BeFalse();
    }
}
