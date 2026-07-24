using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace MealPlanner.Api.FunctionalTests;

[Collection(nameof(MealPlannerApiCollection))]
public sealed class HouseholdEndpointsTests(MealPlannerApiFactory factory)
{
    [Theory]
    [InlineData("GET", "/api/meals/household")]
    [InlineData("POST", "/api/meals/household/invitations")]
    [InlineData("POST", "/api/meals/household/invitations/11111111-1111-1111-1111-111111111111/respond")]
    [InlineData("DELETE", "/api/meals/household/invitations/11111111-1111-1111-1111-111111111111")]
    [InlineData("POST", "/api/meals/household/leave")]
    public async Task Household_endpoints_should_reject_unauthenticated_requests(string method, string route)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var client = factory.CreateClient();

        using var request = new HttpRequestMessage(new HttpMethod(method), route);
        var response = await client.SendAsync(request, cancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Inviting_then_accepting_should_form_a_shared_household()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        // Emails uniques : la base fonctionnelle est partagée et n'est pas réinitialisée entre les tests.
        var suffix = Guid.NewGuid().ToString("N");
        var aliceEmail = $"alice-{suffix}@exemple.fr";
        var bobEmail = $"bob-{suffix}@exemple.fr";

        var alice = await RegisterAsync(aliceEmail, cancellationToken);
        var bob = await RegisterAsync(bobEmail, cancellationToken);

        // Alice invite Bob par email.
        var invite = await alice.PostAsJsonAsync(
            "/api/meals/household/invitations", new { email = bobEmail }, cancellationToken);
        invite.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Bob voit l'invitation reçue, avec l'identité d'Alice, et récupère son identifiant.
        var bobBefore = await GetHouseholdAsync(bob, cancellationToken);
        bobBefore.HasHousehold.Should().BeFalse();
        var incoming = bobBefore.IncomingInvitations.Should().ContainSingle().Subject;
        incoming.Email.Should().Be(aliceEmail);

        // Bob accepte : le foyer commun est créé.
        var respond = await bob.PostAsJsonAsync(
            $"/api/meals/household/invitations/{incoming.Id}/respond", new { accept = true }, cancellationToken);
        respond.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Bob partage désormais un foyer où figure Alice.
        var bobAfter = await GetHouseholdAsync(bob, cancellationToken);
        bobAfter.HasHousehold.Should().BeTrue();
        bobAfter.Members.Should().Contain(member => member.Email == aliceEmail && !member.IsMe);
        bobAfter.Members.Should().Contain(member => member.Email == bobEmail && member.IsMe);
    }

    private async Task<HttpClient> RegisterAsync(string email, CancellationToken cancellationToken)
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new { email, password = "Password1!", displayName = (string?)null },
            cancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(cancellationToken);
        auth.Should().NotBeNull();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        return client;
    }

    private static async Task<HouseholdResponse> GetHouseholdAsync(HttpClient client, CancellationToken cancellationToken)
    {
        var response = await client.GetAsync("/api/meals/household", cancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var household = await response.Content.ReadFromJsonAsync<HouseholdResponse>(cancellationToken);
        household.Should().NotBeNull();
        return household!;
    }

    private sealed record AuthResponse(string AccessToken, string RefreshToken);

    private sealed record HouseholdResponse(
        bool HasHousehold,
        IReadOnlyList<MemberResponse> Members,
        IReadOnlyList<InvitationResponse> IncomingInvitations,
        IReadOnlyList<InvitationResponse> OutgoingInvitations);

    private sealed record MemberResponse(Guid UserId, string Email, string? DisplayName, bool IsMe);

    private sealed record InvitationResponse(Guid Id, string Email, string? DisplayName);
}
