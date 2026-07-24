using MealPlanner.Modules.Meals.Domain;
using MealPlanner.Modules.Meals.Features.DeleteMeal;
using MealPlanner.Modules.Meals.Features.InviteToHousehold;
using MealPlanner.Modules.Meals.Features.LeaveHousehold;
using MealPlanner.Modules.Meals.Features.ListMeals;
using MealPlanner.Modules.Meals.Features.RespondToInvitation;
using MealPlanner.Modules.Meals.Features.UpdateMeal;
using MealPlanner.Modules.Meals.Infrastructure;
using MealPlanner.SharedKernel.Identity;
using MealPlanner.SharedKernel.Integration;
using MealPlanner.SharedKernel.Results;

using Microsoft.EntityFrameworkCore;

namespace MealPlanner.Modules.Meals.IntegrationTests;

[Collection(nameof(MsSqlCollection))]
public sealed class HouseholdSharingTests(MsSqlFixture fixture)
{
    private static readonly Guid Alice = Guid.CreateVersion7();
    private static readonly Guid Bob = Guid.CreateVersion7();
    private const string AliceEmail = "alice@exemple.fr";
    private const string BobEmail = "bob@exemple.fr";

    private readonly StubUserDirectory _directory = new(
        new UserAccount(Alice, AliceEmail, "Alice"),
        new UserAccount(Bob, BobEmail, "Bob"));

    [Fact]
    public async Task Should_share_meals_between_members_of_the_same_household()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await CreateFreshDbContextAsync(cancellationToken);

        dbContext.Meals.Add(new Meal(Alice, "Tarte d'Alice", "", Season.AllYear, MealStyle.Quick, 30));
        dbContext.Meals.Add(new Meal(Bob, "Curry de Bob", "", Season.AllYear, MealStyle.Quick, 40));
        await dbContext.SaveChangesAsync(cancellationToken);

        await FormHouseholdAsync(dbContext, cancellationToken);

        // Alice voit désormais sa recette ET celle de Bob (base commune).
        var aliceView = await ListForAsync(dbContext, Alice, cancellationToken);
        aliceView.Should().BeEquivalentTo(["Curry de Bob", "Tarte d'Alice"]);

        // Symétrique : Bob voit les deux aussi.
        var bobView = await ListForAsync(dbContext, Bob, cancellationToken);
        bobView.Should().BeEquivalentTo(["Curry de Bob", "Tarte d'Alice"]);
    }

    [Fact]
    public async Task Should_let_a_member_edit_and_delete_another_members_meal()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await CreateFreshDbContextAsync(cancellationToken);

        var bobMeal = new Meal(Bob, "Curry de Bob", "", Season.AllYear, MealStyle.Quick, 40);
        var toDelete = new Meal(Bob, "Brouillon de Bob", "", Season.AllYear, MealStyle.Quick, 5);
        dbContext.Meals.AddRange(bobMeal, toDelete);
        await dbContext.SaveChangesAsync(cancellationToken);

        await FormHouseholdAsync(dbContext, cancellationToken);

        // Alice modifie la recette de Bob (édition partagée).
        var update = await new UpdateMealHandler(dbContext, Access(dbContext, Alice)).HandleAsync(
            new UpdateMealCommand(bobMeal.Id, "Curry revisité", "Par Alice", [Season.AllYear], [MealStyle.Healthy], 45, ["curcuma"]),
            cancellationToken);
        update.IsSuccess.Should().BeTrue();

        // Et supprime un brouillon de Bob.
        var delete = await new DeleteMealHandler(dbContext, Access(dbContext, Alice)).HandleAsync(
            new DeleteMealCommand(toDelete.Id), cancellationToken);
        delete.IsSuccess.Should().BeTrue();

        var stored = await dbContext.Meals.SingleAsync(meal => meal.Id == bobMeal.Id, cancellationToken);
        stored.Name.Should().Be("Curry revisité");
        (await dbContext.Meals.AnyAsync(meal => meal.Id == toDelete.Id, cancellationToken)).Should().BeFalse();
    }

    [Fact]
    public async Task Should_isolate_users_without_a_household()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await CreateFreshDbContextAsync(cancellationToken);

        dbContext.Meals.Add(new Meal(Alice, "Tarte d'Alice", "", Season.AllYear, MealStyle.Quick, 30));
        dbContext.Meals.Add(new Meal(Bob, "Curry de Bob", "", Season.AllYear, MealStyle.Quick, 40));
        await dbContext.SaveChangesAsync(cancellationToken);

        var aliceView = await ListForAsync(dbContext, Alice, cancellationToken);
        aliceView.Should().BeEquivalentTo(["Tarte d'Alice"]);
    }

    [Fact]
    public async Task Should_return_to_private_after_leaving_the_household()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await CreateFreshDbContextAsync(cancellationToken);

        dbContext.Meals.Add(new Meal(Alice, "Tarte d'Alice", "", Season.AllYear, MealStyle.Quick, 30));
        dbContext.Meals.Add(new Meal(Bob, "Curry de Bob", "", Season.AllYear, MealStyle.Quick, 40));
        await dbContext.SaveChangesAsync(cancellationToken);

        await FormHouseholdAsync(dbContext, cancellationToken);

        var leave = await new LeaveHouseholdHandler(dbContext, new StubCurrentUser(Bob))
            .HandleAsync(new LeaveHouseholdCommand(), cancellationToken);
        leave.IsSuccess.Should().BeTrue();

        // Bob ne voit plus que sa recette ; Alice de même.
        (await ListForAsync(dbContext, Bob, cancellationToken)).Should().BeEquivalentTo(["Curry de Bob"]);
        (await ListForAsync(dbContext, Alice, cancellationToken)).Should().BeEquivalentTo(["Tarte d'Alice"]);
    }

    [Fact]
    public async Task Should_not_join_when_the_invitation_is_declined()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await CreateFreshDbContextAsync(cancellationToken);

        dbContext.Meals.Add(new Meal(Alice, "Tarte d'Alice", "", Season.AllYear, MealStyle.Quick, 30));
        await dbContext.SaveChangesAsync(cancellationToken);

        await new InviteToHouseholdHandler(dbContext, new StubCurrentUser(Alice), _directory)
            .HandleAsync(new InviteToHouseholdCommand(BobEmail), cancellationToken);
        var invitationId = await PendingInvitationIdForAsync(dbContext, Bob, cancellationToken);

        var decline = await new RespondToInvitationHandler(dbContext, new StubCurrentUser(Bob))
            .HandleAsync(new RespondToInvitationCommand(invitationId, false), cancellationToken);
        decline.IsSuccess.Should().BeTrue();

        // Bob n'a rejoint aucun foyer : il ne voit pas la recette d'Alice.
        (await ListForAsync(dbContext, Bob, cancellationToken)).Should().BeEmpty();
    }

    [Fact]
    public async Task Should_reject_inviting_yourself()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await CreateFreshDbContextAsync(cancellationToken);

        var result = await new InviteToHouseholdHandler(dbContext, new StubCurrentUser(Alice), _directory)
            .HandleAsync(new InviteToHouseholdCommand(AliceEmail), cancellationToken);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public async Task Should_reject_inviting_an_unknown_email()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await CreateFreshDbContextAsync(cancellationToken);

        var result = await new InviteToHouseholdHandler(dbContext, new StubCurrentUser(Alice), _directory)
            .HandleAsync(new InviteToHouseholdCommand("inconnu@exemple.fr"), cancellationToken);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task Should_reject_inviting_someone_already_in_a_household()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = await CreateFreshDbContextAsync(cancellationToken);

        await FormHouseholdAsync(dbContext, cancellationToken);

        // Un troisième utilisateur tente d'inviter Bob, déjà membre du foyer d'Alice.
        var carol = Guid.CreateVersion7();
        var directory = new StubUserDirectory(
            new UserAccount(carol, "carol@exemple.fr", "Carol"),
            new UserAccount(Bob, BobEmail, "Bob"));

        var result = await new InviteToHouseholdHandler(dbContext, new StubCurrentUser(carol), directory)
            .HandleAsync(new InviteToHouseholdCommand(BobEmail), cancellationToken);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Conflict);
    }

    // Alice invite Bob, qui accepte : ils partagent alors le même foyer.
    private async Task FormHouseholdAsync(MealsDbContext dbContext, CancellationToken cancellationToken)
    {
        var invite = await new InviteToHouseholdHandler(dbContext, new StubCurrentUser(Alice), _directory)
            .HandleAsync(new InviteToHouseholdCommand(BobEmail), cancellationToken);
        invite.IsSuccess.Should().BeTrue();

        var invitationId = await PendingInvitationIdForAsync(dbContext, Bob, cancellationToken);

        var respond = await new RespondToInvitationHandler(dbContext, new StubCurrentUser(Bob))
            .HandleAsync(new RespondToInvitationCommand(invitationId, true), cancellationToken);
        respond.IsSuccess.Should().BeTrue();
    }

    private static async Task<Guid> PendingInvitationIdForAsync(
        MealsDbContext dbContext,
        Guid invitedUserId,
        CancellationToken cancellationToken) =>
        await dbContext.HouseholdInvitations
            .Where(invitation =>
                invitation.InvitedUserId == invitedUserId && invitation.Status == InvitationStatus.Pending)
            .Select(invitation => invitation.Id)
            .SingleAsync(cancellationToken);

    private HouseholdAccess Access(MealsDbContext dbContext, Guid userId) =>
        new(dbContext, new StubCurrentUser(userId));

    private async Task<IReadOnlyList<string>> ListForAsync(
        MealsDbContext dbContext,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var result = await new ListMealsHandler(dbContext, Access(dbContext, userId))
            .HandleAsync(new ListMealsQuery(null, 1, 50), cancellationToken);
        return result.Value.Meals.Select(meal => meal.Name).ToList();
    }

    private async Task<MealsDbContext> CreateFreshDbContextAsync(CancellationToken cancellationToken)
    {
        var options = new DbContextOptionsBuilder<MealsDbContext>()
            .UseSqlServer(fixture.ConnectionString)
            .Options;

        var dbContext = new MealsDbContext(options);
        await dbContext.Database.EnsureDeletedAsync(cancellationToken);
        await dbContext.Database.EnsureCreatedAsync(cancellationToken);
        return dbContext;
    }
}
