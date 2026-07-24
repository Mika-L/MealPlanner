using MealPlanner.Modules.Meals.Domain;
using MealPlanner.Modules.Meals.Features.GetHousehold;
using MealPlanner.Modules.Meals.Infrastructure;
using MealPlanner.SharedKernel.Integration;

namespace MealPlanner.Modules.Meals.IntegrationTests;

[Collection(nameof(MsSqlCollection))]
public sealed class GetHouseholdHandlerTests(MsSqlFixture fixture)
{
    private static readonly Guid Alice = Guid.CreateVersion7();
    private static readonly Guid Bob = Guid.CreateVersion7();
    private static readonly Guid Carol = Guid.CreateVersion7();
    private const string AliceEmail = "alice@exemple.fr";
    private const string BobEmail = "bob@exemple.fr";
    private const string CarolEmail = "carol@exemple.fr";

    private readonly StubUserDirectory _directory = new(
        new UserAccount(Alice, AliceEmail, "Alice"),
        new UserAccount(Bob, BobEmail, "Bob"),
        new UserAccount(Carol, CarolEmail, "Carol"));

    [Fact]
    public async Task Should_report_no_household_and_list_only_myself_when_i_share_with_nobody()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await fixture.CreateFreshDbContextAsync(cancellationToken);

        var view = await GetForAsync(dbContext, Alice, cancellationToken);

        view.HasHousehold.Should().BeFalse();
        view.Members.Should().ContainSingle();
        var me = view.Members.Single();
        me.UserId.Should().Be(Alice);
        me.Email.Should().Be(AliceEmail);
        me.DisplayName.Should().Be("Alice");
        me.IsMe.Should().BeTrue();
        view.IncomingInvitations.Should().BeEmpty();
        view.OutgoingInvitations.Should().BeEmpty();
    }

    [Fact]
    public async Task Should_list_household_members_with_their_identity_and_flag_the_current_user()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await fixture.CreateFreshDbContextAsync(cancellationToken);

        await FormHouseholdAsync(dbContext, Alice, Bob, cancellationToken);

        var view = await GetForAsync(dbContext, Alice, cancellationToken);

        view.HasHousehold.Should().BeTrue();
        view.Members.Should().HaveCount(2);

        var alice = view.Members.Single(member => member.UserId == Alice);
        alice.Email.Should().Be(AliceEmail);
        alice.DisplayName.Should().Be("Alice");
        alice.IsMe.Should().BeTrue();

        var bob = view.Members.Single(member => member.UserId == Bob);
        bob.Email.Should().Be(BobEmail);
        bob.DisplayName.Should().Be("Bob");
        bob.IsMe.Should().BeFalse();
    }

    [Fact]
    public async Task Should_list_incoming_pending_invitations_with_the_inviter_identity()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await fixture.CreateFreshDbContextAsync(cancellationToken);

        // Bob invite Alice : côté Alice, l'invitation reçue désigne l'INVITANT (Bob).
        dbContext.HouseholdInvitations.Add(new HouseholdInvitation(Bob, Alice));
        await dbContext.SaveChangesAsync(cancellationToken);

        var view = await GetForAsync(dbContext, Alice, cancellationToken);

        view.IncomingInvitations.Should().ContainSingle();
        var invitation = view.IncomingInvitations.Single();
        invitation.Email.Should().Be(BobEmail);
        invitation.DisplayName.Should().Be("Bob");
        view.OutgoingInvitations.Should().BeEmpty();
    }

    [Fact]
    public async Task Should_list_outgoing_invitations_including_those_sent_by_another_household_member()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await fixture.CreateFreshDbContextAsync(cancellationToken);

        // Alice et Bob partagent un foyer ; c'est Bob qui a invité Carol. Alice doit voir cette invitation
        // « envoyée » (vue foyer) avec l'identité de l'INVITÉE (Carol).
        await FormHouseholdAsync(dbContext, Alice, Bob, cancellationToken);
        dbContext.HouseholdInvitations.Add(new HouseholdInvitation(Bob, Carol));
        await dbContext.SaveChangesAsync(cancellationToken);

        var view = await GetForAsync(dbContext, Alice, cancellationToken);

        view.OutgoingInvitations.Should().ContainSingle();
        var invitation = view.OutgoingInvitations.Single();
        invitation.Email.Should().Be(CarolEmail);
        invitation.DisplayName.Should().Be("Carol");
    }

    [Fact]
    public async Task Should_fall_back_to_empty_identity_when_the_directory_does_not_know_a_user()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await fixture.CreateFreshDbContextAsync(cancellationToken);

        // Un compte inconnu de l'annuaire (jamais provisionné côté vue) invite Alice.
        var ghost = Guid.CreateVersion7();
        dbContext.HouseholdInvitations.Add(new HouseholdInvitation(ghost, Alice));
        await dbContext.SaveChangesAsync(cancellationToken);

        var view = await GetForAsync(dbContext, Alice, cancellationToken);

        var invitation = view.IncomingInvitations.Should().ContainSingle().Subject;
        invitation.Email.Should().BeEmpty();
        invitation.DisplayName.Should().BeNull();
    }

    [Fact]
    public async Task Should_ignore_declined_or_cancelled_invitations()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await fixture.CreateFreshDbContextAsync(cancellationToken);

        var declined = new HouseholdInvitation(Bob, Alice);
        declined.Decline();
        var cancelled = new HouseholdInvitation(Alice, Carol);
        cancelled.Cancel();
        dbContext.HouseholdInvitations.AddRange(declined, cancelled);
        await dbContext.SaveChangesAsync(cancellationToken);

        var view = await GetForAsync(dbContext, Alice, cancellationToken);

        view.IncomingInvitations.Should().BeEmpty();
        view.OutgoingInvitations.Should().BeEmpty();
    }

    // Ancre un foyer partagé directement (sans passer par les handlers d'invitation) : les tests GetHousehold
    // n'ont besoin que de l'état persistant, pas du flux d'acceptation.
    private static async Task FormHouseholdAsync(
        MealsDbContext dbContext,
        Guid firstMember,
        Guid secondMember,
        CancellationToken cancellationToken)
    {
        var household = Household.Create();
        dbContext.Households.Add(household);
        dbContext.HouseholdMembers.Add(new HouseholdMember(household.Id, firstMember));
        dbContext.HouseholdMembers.Add(new HouseholdMember(household.Id, secondMember));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<HouseholdView> GetForAsync(
        MealsDbContext dbContext,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var result = await new GetHouseholdHandler(dbContext, new StubCurrentUser(userId), _directory)
            .HandleAsync(new GetHouseholdQuery(), cancellationToken);
        result.IsSuccess.Should().BeTrue();
        return result.Value;
    }
}
