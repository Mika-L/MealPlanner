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

        builder.Property(invitation => invitation.HouseholdId).IsRequired();
        builder.Property(invitation => invitation.InvitedUserId).IsRequired();
        builder.Property(invitation => invitation.InvitedByUserId).IsRequired();
        builder.Property(invitation => invitation.Status).HasConversion<int>();

        // Requêtes fréquentes : invitations reçues par un utilisateur, invitations d'un foyer.
        builder.HasIndex(invitation => invitation.InvitedUserId);
        builder.HasIndex(invitation => invitation.HouseholdId);

        builder.HasOne<Household>()
            .WithMany()
            .HasForeignKey(invitation => invitation.HouseholdId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
