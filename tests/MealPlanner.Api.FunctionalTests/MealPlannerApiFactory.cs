using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;

using Testcontainers.MsSql;

namespace MealPlanner.Api.FunctionalTests;

/// <summary>
/// Fabrique de test in-memory. L'API démarre en Development et migre au démarrage : on la pointe vers
/// un conteneur SQL Server éphémère, partagé par la collection (une seule instance émulée). Le conteneur
/// est démarré avant la construction de l'hôte (IAsyncLifetime).
///
/// Les surcharges de configuration passent par des <b>variables d'environnement</b> plutôt que par
/// <c>ConfigureAppConfiguration</c> : en modèle minimal-hosting, les sources ajoutées par
/// <see cref="WebApplicationFactory{TEntryPoint}"/> ne sont fusionnées qu'au <c>builder.Build()</c>, donc
/// APRÈS les top-level statements de <c>Program.cs</c> qui enregistrent les services. Les lectures « eager »
/// (chaîne de connexion, paramètres de validation JWT lus dans <c>AddJwtAuthentication</c>) ne verraient
/// alors pas ces surcharges, tandis que les <c>IOptions</c> lazily bound (émission des JWT) si — d'où une
/// clé de signature émise ≠ clé validée. Les variables d'environnement, elles, sont lues par
/// <c>CreateBuilder</c> et donc visibles des deux côtés.
/// </summary>
public sealed class MealPlannerApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string SigningKey = "functional-tests-signing-key-at-least-32-bytes-long!!";
    private const string Issuer = "MealPlanner.Tests";
    private const string Audience = "MealPlanner.Tests";

    private readonly MsSqlContainer _container = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await _container.StartAsync();
        var connectionString = new SqlConnectionStringBuilder(_container.GetConnectionString())
        {
            InitialCatalog = "MealPlannerFunctionalTests",
        }.ConnectionString;

        // Lues « eager » par WebApplication.CreateBuilder (AddEnvironmentVariables), donc effectives pour
        // la validation JWT et le choix de la base — contrairement à un override in-memory tardif.
        Environment.SetEnvironmentVariable("ConnectionStrings__MealsDb", connectionString);
        Environment.SetEnvironmentVariable("ConnectionStrings__IdentityDb", connectionString);
        Environment.SetEnvironmentVariable("Jwt__Issuer", Issuer);
        Environment.SetEnvironmentVariable("Jwt__Audience", Audience);
        Environment.SetEnvironmentVariable("Jwt__SigningKey", SigningKey);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
    }

    public override async ValueTask DisposeAsync()
    {
        Environment.SetEnvironmentVariable("ConnectionStrings__MealsDb", null);
        Environment.SetEnvironmentVariable("ConnectionStrings__IdentityDb", null);
        Environment.SetEnvironmentVariable("Jwt__Issuer", null);
        Environment.SetEnvironmentVariable("Jwt__Audience", null);
        Environment.SetEnvironmentVariable("Jwt__SigningKey", null);

        await base.DisposeAsync();
        await _container.DisposeAsync();
    }
}

[CollectionDefinition(nameof(MealPlannerApiCollection))]
public sealed class MealPlannerApiCollection : ICollectionFixture<MealPlannerApiFactory>;
