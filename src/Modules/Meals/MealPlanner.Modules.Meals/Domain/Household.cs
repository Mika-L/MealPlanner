namespace MealPlanner.Modules.Meals.Domain;

/// <summary>
/// Foyer : unité de partage d'un carnet de recettes. Les recettes accessibles par un membre sont
/// l'union des recettes possédées par tous les membres du foyer (voir <c>HouseholdAccess</c>).
/// Un foyer n'est qu'un point d'ancrage : il ne porte aucune donnée propre, l'appartenance vit dans
/// <see cref="HouseholdMember"/>.
/// </summary>
public sealed class Household
{
    // EF Core
    private Household()
    {
    }

    public Guid Id { get; private set; }

    /// <summary>Crée un nouveau foyer avec un identifiant Guid v7 (assigné par le domaine).</summary>
    public static Household Create() => new() { Id = Guid.CreateVersion7() };
}
