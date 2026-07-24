namespace MealPlanner.SharedKernel.Integration;

/// <summary>Vue minimale d'un compte utilisateur, exposée aux autres modules sans révéler le domaine Identity.</summary>
public sealed record UserAccount(Guid UserId, string Email, string? DisplayName);

/// <summary>
/// Annuaire des utilisateurs, permettant à un module (ex. Meals) de résoudre d'AUTRES utilisateurs —
/// par email ou par identifiant — sans dépendre du module Identity. Implémenté par Identity, consommé
/// via SharedKernel : même schéma de découplage que <see cref="MealPlanner.SharedKernel.Identity.ICurrentUser"/>.
/// </summary>
public interface IUserDirectory
{
    /// <summary>Retrouve un utilisateur par email, ou <c>null</c> s'il n'existe pas.</summary>
    Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken);

    /// <summary>Retrouve les comptes correspondant aux identifiants fournis (ordre non garanti).</summary>
    Task<IReadOnlyList<UserAccount>> GetByIdsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken);
}
