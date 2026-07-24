namespace MealPlanner.Modules.Meals.Domain;

/// <summary>
/// Appartenance d'un utilisateur à un <see cref="Household"/>. Un utilisateur appartient à au plus un
/// foyer à la fois (contrainte d'unicité sur <see cref="UserId"/>).
/// </summary>
public sealed class HouseholdMember
{
    // EF Core
    private HouseholdMember()
    {
    }

    public HouseholdMember(Guid householdId, Guid userId)
    {
        Id = Guid.CreateVersion7();
        HouseholdId = householdId;
        UserId = userId;
    }

    public Guid Id { get; private set; }

    public Guid HouseholdId { get; private set; }

    public Guid UserId { get; private set; }
}
