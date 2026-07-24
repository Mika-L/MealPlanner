using MealPlanner.Modules.Meals.Domain;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MealPlanner.Modules.Meals.Infrastructure.Configurations;

internal sealed class HouseholdMemberConfiguration : IEntityTypeConfiguration<HouseholdMember>
{
    public void Configure(EntityTypeBuilder<HouseholdMember> builder)
    {
        builder.ToTable($"{MealsDbContext.TablePrefix}HouseholdMembers");

        builder.HasKey(member => member.Id);
        builder.Property(member => member.Id).ValueGeneratedNever();

        builder.Property(member => member.HouseholdId).IsRequired();
        builder.Property(member => member.UserId).IsRequired();

        // Un utilisateur appartient à au plus un foyer à la fois.
        builder.HasIndex(member => member.UserId).IsUnique();
        builder.HasIndex(member => member.HouseholdId);

        // Suppression en cascade des membres quand le foyer est supprimé.
        builder.HasOne<Household>()
            .WithMany()
            .HasForeignKey(member => member.HouseholdId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
