using MealPlanner.Modules.Meals.Domain;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MealPlanner.Modules.Meals.Infrastructure.Configurations;

internal sealed class HouseholdConfiguration : IEntityTypeConfiguration<Household>
{
    public void Configure(EntityTypeBuilder<Household> builder)
    {
        builder.ToTable($"{MealsDbContext.TablePrefix}Households");

        builder.HasKey(household => household.Id);

        // Clé assignée par le domaine (Guid v7).
        builder.Property(household => household.Id).ValueGeneratedNever();
    }
}
