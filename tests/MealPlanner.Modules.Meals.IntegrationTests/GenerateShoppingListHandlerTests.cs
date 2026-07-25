using MealPlanner.Modules.Meals.Domain;
using MealPlanner.Modules.Meals.Features.GenerateShoppingList;

namespace MealPlanner.Modules.Meals.IntegrationTests;

[Collection(nameof(MsSqlCollection))]
public sealed class GenerateShoppingListHandlerTests(MsSqlFixture fixture)
{
    private static readonly Guid OwnerId = Guid.CreateVersion7();

    [Fact]
    public async Task Should_aggregate_and_deduplicate_ingredients_across_meals()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await fixture.CreateFreshDbContextAsync(cancellationToken);

        // « Tomate » et « tomate » sont le même ingrédient : une seule ligne, portée par les deux
        // recettes, sous la première graphie rencontrée dans l'ordre du planning.
        var salad = new Meal(OwnerId, "Salade", "", Season.Summer, MealStyle.Light, 15);
        salad.AddIngredient("Tomate");
        salad.AddIngredient("oignon");
        var soup = new Meal(OwnerId, "Soupe", "", Season.Autumn, MealStyle.Healthy, 30);
        soup.AddIngredient("tomate");
        dbContext.Meals.AddRange(salad, soup);
        await dbContext.SaveChangesAsync(cancellationToken);

        var handler = new GenerateShoppingListHandler(dbContext, dbContext.AccessFor(OwnerId));
        var query = new GenerateShoppingListQuery([salad.Id, soup.Id], null);

        var result = await handler.HandleAsync(query, cancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.AlreadyAvailable.Should().BeEmpty();
        result.Value.ToBuy.Select(item => item.Name).Should().Equal("oignon", "Tomate");
        result.Value.ToBuy.Single(item => item.Name == "Tomate")
            .UsedBy.Should().Equal("Salade", "Soupe");
    }

    [Fact]
    public async Task Should_categorize_and_order_items_by_store_aisle()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await fixture.CreateFreshDbContextAsync(cancellationToken);

        // Saisis dans le désordre : la liste doit ressortir dans l'ordre de parcours du magasin.
        var dessert = new Meal(OwnerId, "Tarte", "", Season.Summer, MealStyle.Gourmet, 50);
        dessert.AddIngredient("sucre");
        dessert.AddIngredient("tomate");
        dessert.AddIngredient("poulet");
        dbContext.Meals.Add(dessert);
        await dbContext.SaveChangesAsync(cancellationToken);

        var handler = new GenerateShoppingListHandler(dbContext, dbContext.AccessFor(OwnerId));
        var query = new GenerateShoppingListQuery([dessert.Id], null);

        var result = await handler.HandleAsync(query, cancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.ToBuy.Select(item => (item.Name, item.Category)).Should().Equal(
            ("tomate", IngredientCategory.FruitsAndVegetables),
            ("poulet", IngredientCategory.MeatAndFish),
            ("sucre", IngredientCategory.SweetGrocery));
    }

    [Fact]
    public async Task Should_deduplicate_ingredients_ignoring_accents()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await fixture.CreateFreshDbContextAsync(cancellationToken);

        var gratin = new Meal(OwnerId, "Gratin", "", Season.Winter, MealStyle.Comforting, 45);
        gratin.AddIngredient("Gruyère");
        var quiche = new Meal(OwnerId, "Quiche", "", Season.AllYear, MealStyle.Comforting, 40);
        quiche.AddIngredient("gruyere");
        dbContext.Meals.AddRange(gratin, quiche);
        await dbContext.SaveChangesAsync(cancellationToken);

        var handler = new GenerateShoppingListHandler(dbContext, dbContext.AccessFor(OwnerId));
        var query = new GenerateShoppingListQuery([gratin.Id, quiche.Id], null);

        var result = await handler.HandleAsync(query, cancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.ToBuy.Should().ContainSingle()
            .Which.Name.Should().Be("Gruyère");
    }

    [Fact]
    public async Task Should_set_apart_ingredients_already_available_in_the_fridge()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await fixture.CreateFreshDbContextAsync(cancellationToken);

        var gratin = new Meal(OwnerId, "Gratin", "", Season.Winter, MealStyle.Comforting, 45);
        gratin.AddIngredient("Gruyère râpé");
        gratin.AddIngredient("pomme de terre");
        dbContext.Meals.Add(gratin);
        await dbContext.SaveChangesAsync(cancellationToken);

        var handler = new GenerateShoppingListHandler(dbContext, dbContext.AccessFor(OwnerId));
        // Même correspondance souple que la génération d'idées : « gruyere » couvre « Gruyère râpé ».
        var query = new GenerateShoppingListQuery([gratin.Id], ["gruyere"]);

        var result = await handler.HandleAsync(query, cancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.ToBuy.Should().ContainSingle()
            .Which.Name.Should().Be("pomme de terre");
        result.Value.AlreadyAvailable.Should().ContainSingle()
            .Which.Name.Should().Be("Gruyère râpé");
    }

    [Fact]
    public async Task Should_ignore_duplicate_meal_ids()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await fixture.CreateFreshDbContextAsync(cancellationToken);

        var salad = new Meal(OwnerId, "Salade", "", Season.Summer, MealStyle.Light, 15);
        salad.AddIngredient("tomate");
        dbContext.Meals.Add(salad);
        await dbContext.SaveChangesAsync(cancellationToken);

        var handler = new GenerateShoppingListHandler(dbContext, dbContext.AccessFor(OwnerId));
        var query = new GenerateShoppingListQuery([salad.Id, salad.Id], null);

        var result = await handler.HandleAsync(query, cancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.ToBuy.Should().ContainSingle()
            .Which.UsedBy.Should().Equal("Salade");
    }

    [Fact]
    public async Task Should_reject_a_meal_not_accessible_to_the_user()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await fixture.CreateFreshDbContextAsync(cancellationToken);

        var strangerMeal = new Meal(Guid.CreateVersion7(), "Recette d'un autre", "", Season.AllYear, MealStyle.Quick, 10);
        dbContext.Meals.Add(strangerMeal);
        await dbContext.SaveChangesAsync(cancellationToken);

        var handler = new GenerateShoppingListHandler(dbContext, dbContext.AccessFor(OwnerId));
        var query = new GenerateShoppingListQuery([strangerMeal.Id], null);

        var result = await handler.HandleAsync(query, cancellationToken);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ShoppingList.MealNotFound");
    }

    [Fact]
    public async Task Should_include_meals_shared_by_the_household()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await fixture.CreateFreshDbContextAsync(cancellationToken);

        var partnerId = Guid.CreateVersion7();
        var household = Household.Create();
        dbContext.Households.Add(household);
        dbContext.HouseholdMembers.Add(new HouseholdMember(household.Id, OwnerId));
        dbContext.HouseholdMembers.Add(new HouseholdMember(household.Id, partnerId));

        var partnerMeal = new Meal(partnerId, "Curry du conjoint", "", Season.AllYear, MealStyle.Comforting, 35);
        partnerMeal.AddIngredient("lait de coco");
        dbContext.Meals.Add(partnerMeal);
        await dbContext.SaveChangesAsync(cancellationToken);

        var handler = new GenerateShoppingListHandler(dbContext, dbContext.AccessFor(OwnerId));
        var query = new GenerateShoppingListQuery([partnerMeal.Id], null);

        var result = await handler.HandleAsync(query, cancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.ToBuy.Should().ContainSingle()
            .Which.Name.Should().Be("lait de coco");
    }
}
