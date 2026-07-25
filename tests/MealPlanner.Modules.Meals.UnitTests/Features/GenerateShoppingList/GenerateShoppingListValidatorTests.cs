using MealPlanner.Modules.Meals.Features.GenerateShoppingList;

namespace MealPlanner.Modules.Meals.UnitTests.Features.GenerateShoppingList;

public sealed class GenerateShoppingListValidatorTests
{
    private readonly GenerateShoppingListValidator _validator = new();

    [Fact]
    public void Should_accept_a_valid_query()
    {
        var query = new GenerateShoppingListQuery([Guid.CreateVersion7()], ["tomate"]);

        var result = _validator.Validate(query);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Should_reject_an_empty_plan()
    {
        var query = new GenerateShoppingListQuery([], null);

        var result = _validator.Validate(query);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().ContainSingle(failure => failure.PropertyName == nameof(GenerateShoppingListQuery.MealIds));
    }

    [Fact]
    public void Should_reject_a_plan_larger_than_thirty_meals()
    {
        var mealIds = Enumerable.Range(0, 31).Select(_ => Guid.CreateVersion7()).ToList();
        var query = new GenerateShoppingListQuery(mealIds, null);

        var result = _validator.Validate(query);

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Should_reject_an_empty_meal_id()
    {
        var query = new GenerateShoppingListQuery([Guid.Empty], null);

        var result = _validator.Validate(query);

        result.IsValid.Should().BeFalse();
    }
}
