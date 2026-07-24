namespace MealPlanner.Modules.Meals.Domain;

/// <summary>Statut d'une invitation à rejoindre un foyer.</summary>
public enum InvitationStatus
{
    Pending = 0,
    Accepted = 1,
    Declined = 2,
    Cancelled = 3,
}

/// <summary>
/// Invitation d'un utilisateur à rejoindre un <see cref="Household"/>. L'invité doit l'accepter
/// explicitement (consentement) : rejoindre un foyer met ses recettes en commun.
/// </summary>
public sealed class HouseholdInvitation
{
    // EF Core
    private HouseholdInvitation()
    {
    }

    public HouseholdInvitation(Guid householdId, Guid invitedUserId, Guid invitedByUserId)
    {
        Id = Guid.CreateVersion7();
        HouseholdId = householdId;
        InvitedUserId = invitedUserId;
        InvitedByUserId = invitedByUserId;
        Status = InvitationStatus.Pending;
    }

    public Guid Id { get; private set; }

    public Guid HouseholdId { get; private set; }

    /// <summary>Utilisateur invité (destinataire).</summary>
    public Guid InvitedUserId { get; private set; }

    /// <summary>Utilisateur à l'origine de l'invitation.</summary>
    public Guid InvitedByUserId { get; private set; }

    public InvitationStatus Status { get; private set; }

    public void Accept() => Status = InvitationStatus.Accepted;

    public void Decline() => Status = InvitationStatus.Declined;

    public void Cancel() => Status = InvitationStatus.Cancelled;
}
