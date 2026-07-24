using MealPlanner.Modules.Meals.Domain;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MealPlanner.Modules.Meals.Infrastructure.Configurations;

internal sealed class HouseholdInvitationConfiguration : IEntityTypeConfiguration<HouseholdInvitation>
{
    public void Configure(EntityTypeBuilder<HouseholdInvitation> builder)
    {
        builder.ToTable($"{MealsDbContext.TablePrefix}HouseholdInvitations");

        builder.HasKey(invitation => invitation.Id);
        builder.Property(invitation => invitation.Id).ValueGeneratedNever();

        builder.Property(invitation => invitation.InvitedByUserId).IsRequired();
        builder.Property(invitation => invitation.InvitedUserId).IsRequired();
        builder.Property(invitation => invitation.Status).HasConversion<int>();
        builder.Property(invitation => invitation.CreatedAt).IsRequired();

        // Requête fréquente : invitations reçues par un utilisateur.
        builder.HasIndex(invitation => invitation.InvitedUserId);

        // Une seule invitation en attente par couple (expéditeur, destinataire) : ferme la race du double
        // POST d'invitation identique côté SQL (le handler catche la DbUpdateException correspondante).
        builder.HasIndex(invitation => new { invitation.InvitedByUserId, invitation.InvitedUserId })
            .IsUnique()
            .HasFilter($"[{nameof(HouseholdInvitation.Status)}] = {(int)InvitationStatus.Pending}");
    }
}
