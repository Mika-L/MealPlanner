using MealPlanner.Modules.Meals.Domain;
using MealPlanner.Modules.Meals.Features.CreateMeal;
using MealPlanner.Modules.Meals.Features.LeaveHousehold;
using MealPlanner.Modules.Meals.Features.ListMeals;
using MealPlanner.Modules.Meals.Infrastructure;

namespace MealPlanner.Modules.Meals.IntegrationTests;

/// <summary>
/// Sémantique produit assumée : une recette appartient à son CRÉATEUR, jamais au foyer. Le partage n'est
/// qu'une vue (union des recettes des membres) ; quand le créateur quitte le foyer, ses recettes — même
/// celles créées pendant l'appartenance — repartent avec lui et disparaissent de la vue des autres.
/// </summary>
[Collection(nameof(MsSqlCollection))]
public sealed class HouseholdMealOwnershipTests(MsSqlFixture fixture)
{
    private static readonly Guid Alice = Guid.CreateVersion7();
    private static readonly Guid Bob = Guid.CreateVersion7();

    [Fact]
    public async Task Should_keep_a_recipe_created_during_membership_with_its_creator_when_they_leave()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await fixture.CreateFreshDbContextAsync(cancellationToken);

        // Alice et Bob partagent un foyer.
        var household = Household.Create();
        dbContext.Households.Add(household);
        dbContext.HouseholdMembers.Add(new HouseholdMember(household.Id, Alice));
        dbContext.HouseholdMembers.Add(new HouseholdMember(household.Id, Bob));
        await dbContext.SaveChangesAsync(cancellationToken);

        // Alice crée une recette PENDANT l'appartenance : elle en est la propriétaire (OwnerId = Alice).
        var create = await new CreateMealHandler(dbContext, new StubCurrentUser(Alice)).HandleAsync(
            new CreateMealCommand(
                "Tarte d'Alice", "", [Season.AllYear], [MealStyle.Quick], 30, ["pommes"]),
            cancellationToken);
        create.IsSuccess.Should().BeTrue();

        // Tant qu'ils partagent le foyer, Bob voit la recette d'Alice (vue partagée).
        (await ListForAsync(dbContext, Bob, cancellationToken)).Should().Contain("Tarte d'Alice");

        // Alice quitte le foyer : sa recette repart avec elle.
        var leave = await new LeaveHouseholdHandler(dbContext, new StubCurrentUser(Alice))
            .HandleAsync(new LeaveHouseholdCommand(), cancellationToken);
        leave.IsSuccess.Should().BeTrue();

        // Bob ne voit plus la recette d'Alice ; Alice la conserve (elle en reste propriétaire).
        (await ListForAsync(dbContext, Bob, cancellationToken)).Should().NotContain("Tarte d'Alice");
        (await ListForAsync(dbContext, Alice, cancellationToken)).Should().Contain("Tarte d'Alice");
    }

    private async Task<IReadOnlyList<string>> ListForAsync(
        MealsDbContext dbContext,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var result = await new ListMealsHandler(dbContext, dbContext.AccessFor(userId))
            .HandleAsync(new ListMealsQuery(null, 1, 50), cancellationToken);
        return result.Value.Meals.Select(meal => meal.Name).ToList();
    }
}
