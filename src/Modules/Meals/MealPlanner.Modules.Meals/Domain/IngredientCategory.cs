namespace MealPlanner.Modules.Meals.Domain;

/// <summary>
/// Rayon de magasin d'un ingrédient (un ingrédient n'appartient qu'à un rayon : pas de <see cref="FlagsAttribute"/>).
/// L'ordre des valeurs est l'ordre de parcours en magasin : il porte le tri de la liste de courses,
/// côté API comme côté front. Réordonner les valeurs change l'affichage de la liste.
/// </summary>
public enum IngredientCategory
{
    FruitsAndVegetables = 0,
    MeatAndFish = 1,
    Dairy = 2,
    SavoryGrocery = 3,
    SweetGrocery = 4,
    Bakery = 5,
    Frozen = 6,
    Beverages = 7,

    /// <summary>Repli : aucun mot-clé connu dans le nom de l'ingrédient.</summary>
    Other = 8,
}
