using MealPlanner.Modules.Identity.Domain;
using MealPlanner.SharedKernel.Integration;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MealPlanner.Modules.Identity.Authentication;

/// <summary>
/// Implémentation Identity de <see cref="IUserDirectory"/> : expose aux autres modules une vue minimale
/// des comptes (résolution email → utilisateur, hydratation par identifiants) sans fuiter le type <see cref="AppUser"/>.
/// </summary>
internal sealed class UserDirectory(UserManager<AppUser> userManager) : IUserDirectory
{
    public async Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(email);
        return user is null ? null : ToAccount(user);
    }

    public async Task<IReadOnlyList<UserAccount>> GetByIdsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken)
    {
        if (userIds.Count == 0)
        {
            return [];
        }

        var ids = userIds.ToArray();
        var users = await userManager.Users
            .Where(user => ids.Contains(user.Id))
            .ToListAsync(cancellationToken);

        return users.Select(ToAccount).ToList();
    }

    private static UserAccount ToAccount(AppUser user) =>
        new(user.Id, user.Email ?? string.Empty, user.DisplayName);
}
