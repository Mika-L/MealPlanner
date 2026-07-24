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
/// Invitation entre deux utilisateurs à partager un carnet de recettes. Elle ne référence AUCUN foyer :
/// le <see cref="Household"/> est résolu (ou créé) uniquement à l'acceptation (voir
/// <c>RespondToInvitationHandler</c>). L'invité doit accepter explicitement (consentement) : rejoindre un
/// foyer met ses recettes en commun.
/// </summary>
public sealed class HouseholdInvitation
{
    // EF Core
    private HouseholdInvitation()
    {
    }

    public HouseholdInvitation(Guid invitedByUserId, Guid invitedUserId)
    {
        Id = Guid.CreateVersion7();
        InvitedByUserId = invitedByUserId;
        InvitedUserId = invitedUserId;
        Status = InvitationStatus.Pending;
        CreatedAt = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }

    /// <summary>Utilisateur à l'origine de l'invitation.</summary>
    public Guid InvitedByUserId { get; private set; }

    /// <summary>Utilisateur invité (destinataire).</summary>
    public Guid InvitedUserId { get; private set; }

    public InvitationStatus Status { get; private set; }

    /// <summary>Date de création (UTC), assignée au ctor. Sert à ordonner les invitations.</summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>Date de réponse (UTC) : acceptation, refus ou annulation. <c>null</c> tant que Pending.</summary>
    public DateTime? RespondedAt { get; private set; }

    public void Accept() => Respond(InvitationStatus.Accepted);

    public void Decline() => Respond(InvitationStatus.Declined);

    public void Cancel() => Respond(InvitationStatus.Cancelled);

    private void Respond(InvitationStatus status)
    {
        Status = status;
        RespondedAt = DateTime.UtcNow;
    }
}
