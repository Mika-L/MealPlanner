using MealPlanner.Modules.Meals.Infrastructure;

using Microsoft.EntityFrameworkCore;

namespace MealPlanner.Modules.Meals.IntegrationTests;

/// <summary>
/// Fabriques partagées par les tests d'intégration Meals : elles évitent de recopier la création d'un
/// schéma vierge et la construction répétée d'un <see cref="HouseholdAccess"/> (scoping foyer d'un
/// utilisateur donné) dans chaque classe de test.
/// </summary>
internal static class MealsIntegrationTestExtensions
{
    /// <summary>Recompose un schéma vierge sur la base dédiée du conteneur partagé (tests séquentiels).</summary>
    public static async Task<MealsDbContext> CreateFreshDbContextAsync(
        this MsSqlFixture fixture,
        CancellationToken cancellationToken)
    {
        var options = new DbContextOptionsBuilder<MealsDbContext>()
            .UseSqlServer(fixture.ConnectionString)
            .Options;

        var dbContext = new MealsDbContext(options);
        await dbContext.Database.EnsureDeletedAsync(cancellationToken);
        await dbContext.Database.EnsureCreatedAsync(cancellationToken);
        return dbContext;
    }

    /// <summary>Scoping « ce que voit/édite <paramref name="userId"/> » (ses recettes + celles de son foyer).</summary>
    public static HouseholdAccess AccessFor(this MealsDbContext dbContext, Guid userId) =>
        new(dbContext, new StubCurrentUser(userId));
}
