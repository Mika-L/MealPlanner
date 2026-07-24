using MealPlanner.Modules.Meals.Domain;
using MealPlanner.Modules.Meals.Features.CancelInvitation;
using MealPlanner.Modules.Meals.Features.GetHousehold;
using MealPlanner.Modules.Meals.Infrastructure;
using MealPlanner.SharedKernel.Integration;
using MealPlanner.SharedKernel.Results;

using Microsoft.EntityFrameworkCore;

namespace MealPlanner.Modules.Meals.IntegrationTests;

[Collection(nameof(MsSqlCollection))]
public sealed class CancelInvitationHandlerTests(MsSqlFixture fixture)
{
    private static readonly Guid Alice = Guid.CreateVersion7();
    private static readonly Guid Bob = Guid.CreateVersion7();
    private static readonly Guid Carol = Guid.CreateVersion7();
    private const string AliceEmail = "alice@exemple.fr";
    private const string BobEmail = "bob@exemple.fr";

    private readonly StubUserDirectory _directory = new(
        new UserAccount(Alice, AliceEmail, "Alice"),
        new UserAccount(Bob, BobEmail, "Bob"));

    [Fact]
    public async Task Should_cancel_a_pending_invitation_and_remove_it_from_the_pending_views()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await fixture.CreateFreshDbContextAsync(cancellationToken);

        var invitation = new HouseholdInvitation(Alice, Bob);
        dbContext.HouseholdInvitations.Add(invitation);
        await dbContext.SaveChangesAsync(cancellationToken);

        var result = await new CancelInvitationHandler(dbContext, new StubCurrentUser(Alice))
            .HandleAsync(new CancelInvitationCommand(invitation.Id), cancellationToken);

        result.IsSuccess.Should().BeTrue();

        var stored = await dbContext.HouseholdInvitations
            .SingleAsync(candidate => candidate.Id == invitation.Id, cancellationToken);
        stored.Status.Should().Be(InvitationStatus.Cancelled);
        stored.RespondedAt.Should().NotBeNull();

        // L'invitation annulée ne figure plus ni dans les invitations envoyées par Alice ni dans celles
        // reçues par Bob.
        (await GetForAsync(dbContext, Alice, cancellationToken)).OutgoingInvitations.Should().BeEmpty();
        (await GetForAsync(dbContext, Bob, cancellationToken)).IncomingInvitations.Should().BeEmpty();
    }

    [Fact]
    public async Task Should_not_reveal_an_invitation_cancelled_by_someone_other_than_its_sender()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await fixture.CreateFreshDbContextAsync(cancellationToken);

        // Alice a envoyé l'invitation ; ni le destinataire (Bob) ni un tiers (Carol) ne peuvent l'annuler.
        var invitation = new HouseholdInvitation(Alice, Bob);
        dbContext.HouseholdInvitations.Add(invitation);
        await dbContext.SaveChangesAsync(cancellationToken);

        var byInvitee = await new CancelInvitationHandler(dbContext, new StubCurrentUser(Bob))
            .HandleAsync(new CancelInvitationCommand(invitation.Id), cancellationToken);
        byInvitee.IsFailure.Should().BeTrue();
        byInvitee.Error.Type.Should().Be(ErrorType.NotFound);

        var byStranger = await new CancelInvitationHandler(dbContext, new StubCurrentUser(Carol))
            .HandleAsync(new CancelInvitationCommand(invitation.Id), cancellationToken);
        byStranger.IsFailure.Should().BeTrue();
        byStranger.Error.Type.Should().Be(ErrorType.NotFound);

        // L'invitation reste intacte (toujours en attente).
        var stored = await dbContext.HouseholdInvitations
            .SingleAsync(candidate => candidate.Id == invitation.Id, cancellationToken);
        stored.Status.Should().Be(InvitationStatus.Pending);
    }

    [Fact]
    public async Task Should_reject_cancelling_an_invitation_that_is_no_longer_pending()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await fixture.CreateFreshDbContextAsync(cancellationToken);

        var invitation = new HouseholdInvitation(Alice, Bob);
        invitation.Decline();
        dbContext.HouseholdInvitations.Add(invitation);
        await dbContext.SaveChangesAsync(cancellationToken);

        var result = await new CancelInvitationHandler(dbContext, new StubCurrentUser(Alice))
            .HandleAsync(new CancelInvitationCommand(invitation.Id), cancellationToken);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Conflict);
    }

    private async Task<HouseholdView> GetForAsync(
        MealsDbContext dbContext,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var result = await new GetHouseholdHandler(dbContext, new StubCurrentUser(userId), _directory)
            .HandleAsync(new GetHouseholdQuery(), cancellationToken);
        return result.Value;
    }
}
