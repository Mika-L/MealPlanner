using MealPlanner.Modules.Meals.Domain;
using MealPlanner.Modules.Meals.Features.GetHousehold;
using MealPlanner.Modules.Meals.Features.InviteToHousehold;
using MealPlanner.Modules.Meals.Features.RespondToInvitation;
using MealPlanner.Modules.Meals.Infrastructure;
using MealPlanner.SharedKernel.Integration;
using MealPlanner.SharedKernel.Results;

using Microsoft.EntityFrameworkCore;

namespace MealPlanner.Modules.Meals.IntegrationTests;

[Collection(nameof(MsSqlCollection))]
public sealed class RespondToInvitationHandlerTests(MsSqlFixture fixture)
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
    public async Task Should_reject_accepting_an_invitation_while_already_in_a_household()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await fixture.CreateFreshDbContextAsync(cancellationToken);

        // Deux invitations en attente visent Bob avant qu'il n'ait de foyer (Alice et Carol l'ont invité).
        await InviteAsync(dbContext, Alice, BobEmail, cancellationToken);
        await InviteAsync(dbContext, Carol, BobEmail, cancellationToken);

        // Bob accepte celle d'Alice : il rejoint le foyer d'Alice.
        var joinAlice = await RespondAsync(dbContext, Bob, await PendingIdAsync(dbContext, Alice, Bob, cancellationToken), true, cancellationToken);
        joinAlice.IsSuccess.Should().BeTrue();

        // Il ne peut plus accepter celle de Carol : un utilisateur appartient à au plus un foyer.
        var joinCarol = await RespondAsync(dbContext, Bob, await PendingIdAsync(dbContext, Carol, Bob, cancellationToken), true, cancellationToken);

        joinCarol.IsFailure.Should().BeTrue();
        joinCarol.Error.Type.Should().Be(ErrorType.Conflict);
        joinCarol.Error.Code.Should().Be("Household.AlreadyInHousehold");
    }

    [Fact]
    public async Task Should_not_create_a_household_when_an_invitation_is_merely_sent()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await fixture.CreateFreshDbContextAsync(cancellationToken);

        await InviteAsync(dbContext, Alice, BobEmail, cancellationToken);

        // Inviter ne crée plus de foyer : Alice reste sans foyer, l'invitation apparaît juste comme envoyée.
        var view = await GetForAsync(dbContext, Alice, cancellationToken);
        view.HasHousehold.Should().BeFalse();
        view.OutgoingInvitations.Should().ContainSingle(invitation => invitation.Email == BobEmail);

        (await dbContext.HouseholdMembers.AnyAsync(cancellationToken)).Should().BeFalse();
        (await dbContext.Households.AnyAsync(cancellationToken)).Should().BeFalse();
    }

    [Fact]
    public async Task Should_form_one_household_from_cross_invitations_and_let_the_leftover_be_declined()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await fixture.CreateFreshDbContextAsync(cancellationToken);

        // A↔B : chacun invite l'autre pendant qu'aucun n'a de foyer.
        await InviteAsync(dbContext, Alice, BobEmail, cancellationToken);
        await InviteAsync(dbContext, Bob, AliceEmail, cancellationToken);

        // Bob accepte l'invitation d'Alice : le foyer est créé avec les deux.
        var join = await RespondAsync(dbContext, Bob, await PendingIdAsync(dbContext, Alice, Bob, cancellationToken), true, cancellationToken);
        join.IsSuccess.Should().BeTrue();

        var bobView = await GetForAsync(dbContext, Bob, cancellationToken);
        bobView.HasHousehold.Should().BeTrue();
        bobView.Members.Select(member => member.UserId).Should().BeEquivalentTo([Alice, Bob]);

        // L'invitation croisée restante (Bob→Alice) est toujours en attente : Alice ne peut pas l'accepter
        // (déjà dans un foyer) mais peut la refuser — pas d'impasse.
        var leftoverId = await PendingIdAsync(dbContext, Bob, Alice, cancellationToken);

        var acceptLeftover = await RespondAsync(dbContext, Alice, leftoverId, true, cancellationToken);
        acceptLeftover.IsFailure.Should().BeTrue();
        acceptLeftover.Error.Type.Should().Be(ErrorType.Conflict);

        var declineLeftover = await RespondAsync(dbContext, Alice, leftoverId, false, cancellationToken);
        declineLeftover.IsSuccess.Should().BeTrue();

        // Le foyer commun est intact et plus aucune invitation ne reste en attente.
        (await GetForAsync(dbContext, Alice, cancellationToken)).Members
            .Select(member => member.UserId).Should().BeEquivalentTo([Alice, Bob]);
        (await dbContext.HouseholdInvitations
                .AnyAsync(invitation => invitation.Status == InvitationStatus.Pending, cancellationToken))
            .Should().BeFalse();
    }

    private async Task InviteAsync(MealsDbContext dbContext, Guid inviter, string inviteeEmail, CancellationToken cancellationToken)
    {
        var result = await new InviteToHouseholdHandler(dbContext, new StubCurrentUser(inviter), _directory)
            .HandleAsync(new InviteToHouseholdCommand(inviteeEmail), cancellationToken);
        result.IsSuccess.Should().BeTrue();
    }

    private static async Task<Result> RespondAsync(
        MealsDbContext dbContext,
        Guid invitedUser,
        Guid invitationId,
        bool accept,
        CancellationToken cancellationToken) =>
        await new RespondToInvitationHandler(dbContext, new StubCurrentUser(invitedUser))
            .HandleAsync(new RespondToInvitationCommand(invitationId, accept), cancellationToken);

    private static async Task<Guid> PendingIdAsync(
        MealsDbContext dbContext,
        Guid inviter,
        Guid invitee,
        CancellationToken cancellationToken) =>
        await dbContext.HouseholdInvitations
            .Where(invitation =>
                invitation.InvitedByUserId == inviter
                && invitation.InvitedUserId == invitee
                && invitation.Status == InvitationStatus.Pending)
            .Select(invitation => invitation.Id)
            .SingleAsync(cancellationToken);

    private async Task<HouseholdView> GetForAsync(MealsDbContext dbContext, Guid userId, CancellationToken cancellationToken)
    {
        var result = await new GetHouseholdHandler(dbContext, new StubCurrentUser(userId), _directory)
            .HandleAsync(new GetHouseholdQuery(), cancellationToken);
        return result.Value;
    }
}
