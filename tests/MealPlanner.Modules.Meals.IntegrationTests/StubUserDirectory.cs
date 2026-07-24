using MealPlanner.SharedKernel.Integration;

namespace MealPlanner.Modules.Meals.IntegrationTests;

/// <summary>Annuaire utilisateur figé pour les tests, sans dépendance au module Identity.</summary>
internal sealed class StubUserDirectory(params UserAccount[] accounts) : IUserDirectory
{
    public Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken) =>
        Task.FromResult(accounts.FirstOrDefault(account =>
            string.Equals(account.Email, email, StringComparison.OrdinalIgnoreCase)));

    public Task<IReadOnlyList<UserAccount>> GetByIdsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<UserAccount>>(
            accounts.Where(account => userIds.Contains(account.UserId)).ToList());
}
