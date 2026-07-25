namespace MealPlanner.Modules.Meals.Domain;

/// <summary>
/// Déduit le rayon de magasin d'un ingrédient à partir de son nom, par dictionnaire de mots-clés
/// (<see cref="IngredientKeywords"/>) : règle déterministe, sans appel externe ni stockage.
/// </summary>
public static class IngredientCategorizer
{
    /// <summary>
    /// Mots-clés normalisés, du plus long au plus court : « lait de coco » (épicerie salée) est ainsi
    /// essayé avant « lait » (crèmerie). À longueur égale, l'ordre de déclaration tranche (le tri LINQ
    /// est stable), c'est-à-dire l'ordre de parcours du magasin.
    /// </summary>
    private static readonly (string Keyword, IngredientCategory Category)[] KeywordsByPrecedence = BuildIndex();

    /// <summary>
    /// Rayon de l'ingrédient, <see cref="IngredientCategory.Other"/> si son nom ne contient aucun
    /// mot-clé connu.
    /// </summary>
    public static IngredientCategory Categorize(string ingredientName)
    {
        // Mots entiers uniquement : le nom est encadré d'espaces pour que « ail » ne matche pas
        // « paille ». Un mot-clé multi-mots reste cherché tel quel (« lait de coco »).
        var paddedName = $" {SearchText.Normalize(ingredientName)} ";

        foreach (var (keyword, category) in KeywordsByPrecedence)
        {
            if (paddedName.Contains($" {keyword} ", StringComparison.Ordinal))
            {
                return category;
            }
        }

        return IngredientCategory.Other;
    }

    private static (string Keyword, IngredientCategory Category)[] BuildIndex()
    {
        var entries = IngredientKeywords.ByCategory
            .SelectMany(aisle => aisle.Value.Select(keyword =>
                (Keyword: SearchText.Normalize(keyword), Category: aisle.Key)))
            .ToList();

        // Le dictionnaire fait quelques centaines d'entrées maintenues à la main : un mot-clé en double
        // (a fortiori entre deux rayons) rendrait le classement arbitraire, on préfère échouer au
        // chargement plutôt que de ranger silencieusement le lait avec la charcuterie.
        var duplicates = entries
            .GroupBy(entry => entry.Keyword)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToList();

        if (duplicates.Count > 0)
        {
            throw new InvalidOperationException(
                $"Mots-clés d'ingrédient en double : {string.Join(", ", duplicates)}.");
        }

        if (entries.Exists(entry => entry.Keyword.Length == 0))
        {
            throw new InvalidOperationException("Le dictionnaire d'ingrédients contient un mot-clé vide.");
        }

        return [.. entries.OrderByDescending(entry => entry.Keyword.Length)];
    }
}
