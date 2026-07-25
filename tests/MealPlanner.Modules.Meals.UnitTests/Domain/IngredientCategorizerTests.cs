using MealPlanner.Modules.Meals.Domain;
using MealPlanner.Modules.Meals.Infrastructure;

namespace MealPlanner.Modules.Meals.UnitTests.Domain;

public sealed class IngredientCategorizerTests
{
    [Theory]
    [InlineData("tomate", IngredientCategory.FruitsAndVegetables)]
    [InlineData("pomme de terre", IngredientCategory.FruitsAndVegetables)]
    [InlineData("poulet", IngredientCategory.MeatAndFish)]
    [InlineData("lardons", IngredientCategory.MeatAndFish)]
    [InlineData("Gruyère râpé", IngredientCategory.Dairy)]
    [InlineData("œuf", IngredientCategory.Dairy)]
    [InlineData("oeufs", IngredientCategory.Dairy)]
    [InlineData("riz arborio", IngredientCategory.SavoryGrocery)]
    [InlineData("pois chiche", IngredientCategory.SavoryGrocery)]
    [InlineData("sucre", IngredientCategory.SweetGrocery)]
    [InlineData("pain de mie", IngredientCategory.Bakery)]
    [InlineData("petits pois surgelés", IngredientCategory.Frozen)]
    [InlineData("vin blanc", IngredientCategory.Beverages)]
    public void Should_classify_an_ingredient_in_its_store_aisle(string ingredient, IngredientCategory expected)
    {
        var category = IngredientCategorizer.Categorize(ingredient);

        category.Should().Be(expected);
    }

    // Chaque paire vérifie la seule règle qui départage les mots-clés : le plus long gagne.
    [Theory]
    [InlineData("lait de coco", IngredientCategory.SavoryGrocery)]
    [InlineData("lait", IngredientCategory.Dairy)]
    [InlineData("crème pâtissière", IngredientCategory.SweetGrocery)]
    [InlineData("crème fraîche", IngredientCategory.Dairy)]
    [InlineData("thon en boîte", IngredientCategory.SavoryGrocery)]
    [InlineData("thon", IngredientCategory.MeatAndFish)]
    [InlineData("chocolat en poudre", IngredientCategory.Beverages)]
    [InlineData("chocolat", IngredientCategory.SweetGrocery)]
    [InlineData("lait d'amande", IngredientCategory.Dairy)]
    [InlineData("amande", IngredientCategory.SavoryGrocery)]
    [InlineData("levure chimique", IngredientCategory.SweetGrocery)]
    [InlineData("levure fraîche", IngredientCategory.Dairy)]
    [InlineData("haricot vert", IngredientCategory.FruitsAndVegetables)]
    [InlineData("haricot rouge", IngredientCategory.SavoryGrocery)]
    [InlineData("gingembre moulu", IngredientCategory.SavoryGrocery)]
    [InlineData("gingembre", IngredientCategory.FruitsAndVegetables)]
    [InlineData("cordon bleu", IngredientCategory.Frozen)]
    [InlineData("bleu", IngredientCategory.Dairy)]
    [InlineData("sucre glace", IngredientCategory.SweetGrocery)]
    [InlineData("glace vanille", IngredientCategory.Frozen)]
    public void Should_prefer_the_most_specific_keyword(string ingredient, IngredientCategory expected)
    {
        var category = IngredientCategorizer.Categorize(ingredient);

        category.Should().Be(expected);
    }

    [Theory]
    [InlineData("huile d'olive", IngredientCategory.SavoryGrocery)]
    [InlineData("jus d'orange", IngredientCategory.Beverages)]
    public void Should_match_the_leading_word_of_an_elided_name(string ingredient, IngredientCategory expected)
    {
        var category = IngredientCategorizer.Categorize(ingredient);

        category.Should().Be(expected);
    }

    [Fact]
    public void Should_not_match_a_keyword_buried_inside_another_word()
    {
        // « ail » est un mot-clé, « paille » n'en est pas un : la correspondance est par mot entier.
        var category = IngredientCategorizer.Categorize("paille");

        category.Should().Be(IngredientCategory.Other);
    }

    [Fact]
    public void Should_fall_back_to_other_for_an_unknown_ingredient()
    {
        var category = IngredientCategorizer.Categorize("pousse de bambou");

        category.Should().Be(IngredientCategory.Other);
    }

    [Fact]
    public void Should_not_declare_the_same_keyword_in_two_aisles()
    {
        var keywords = IngredientKeywords.ByCategory
            .SelectMany(aisle => aisle.Value.Select(SearchText.Normalize))
            .ToList();

        keywords.Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void Should_not_declare_an_empty_keyword()
    {
        var keywords = IngredientKeywords.ByCategory.SelectMany(aisle => aisle.Value);

        keywords.Should().OnlyContain(keyword => keyword.Trim().Length > 0);
    }

    [Fact]
    public void Should_classify_every_keyword_in_the_aisle_that_declares_it()
    {
        // Invariant qui rend le tri par longueur suffisant : ajouter un mot-clé dans le mauvais rayon
        // (ou un mot-clé plus court qu'un homonyme d'un autre rayon) casse ce test.
        var misplaced = IngredientKeywords.ByCategory
            .SelectMany(aisle => aisle.Value.Select(keyword => (keyword, aisle.Key)))
            .Where(entry => IngredientCategorizer.Categorize(entry.keyword) != entry.Key)
            .ToList();

        misplaced.Should().BeEmpty();
    }

    [Fact]
    public void Should_not_leave_the_starting_catalogue_uncategorized()
    {
        // Filet de sécurité : le dictionnaire doit rester synchronisé avec le catalogue de démarrage.
        var ingredients = MealsCatalogTemplate.CreateFor(Guid.CreateVersion7())
            .SelectMany(meal => meal.Ingredients.Select(ingredient => ingredient.Name))
            .Distinct()
            .ToList();

        ingredients.Should().OnlyContain(name =>
            IngredientCategorizer.Categorize(name) != IngredientCategory.Other);
    }
}
