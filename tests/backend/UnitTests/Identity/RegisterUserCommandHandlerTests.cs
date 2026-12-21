using ErrorOr;
using Microsoft.Extensions.Time.Testing;
using VyatStat.Identity.Application.Features.Invites.Abstractions;
using VyatStat.Identity.Application.Features.Sessions.Abstractions;
using VyatStat.Identity.Application.Features.Users;
using VyatStat.Identity.Application.Features.Users.Abstractions;
using VyatStat.Identity.Application.Features.Users.Commands.RegisterUser;
using VyatStat.Identity.Application.Features.Users.Queries.GetCurrentUser;
using VyatStat.Identity.Application.Features.Users.Queries.GetUsers;
using VyatStat.Identity.Domain.Invites;
using VyatStat.Kernel.Application.Pagination;

namespace VyatStat.UnitTests.Identity;

public sealed class RegisterUserCommandHandlerTests
{
    readonly FakeInvites _invites = new();
    readonly FakeAccounts _accounts = new();
    readonly FakeSessions _sessions = new();

    [Fact]
    public async Task NoGeneratedInvite_Registering_ReturnsInviteInvalidAndCreatesNoUser()
    {
        // Given
        var command = Command("any-code");

        // When
        var result = await Handle(command);

        // Then
        result.FirstError.Code.ShouldBe("Identity.Registration.InviteInvalid");
        result.FirstError.Type.ShouldBe(ErrorType.Forbidden);
        _accounts.Created.ShouldBeEmpty();
    }

    [Fact]
    public async Task WrongInviteCode_Registering_ReturnsInviteInvalidAndCreatesNoUser()
    {
        // Given
        _invites.Current = RegistrationInvite.Create(new FakeTimeProvider());
        var command = Command("wrong");

        // When
        var result = await Handle(command);

        // Then
        result.FirstError.Code.ShouldBe("Identity.Registration.InviteInvalid");
        _accounts.Created.ShouldBeEmpty();
    }

    [Fact]
    public async Task CurrentInviteCode_Registering_CreatesUserStartsSessionAndReturnsId()
    {
        // Given
        _invites.Current = RegistrationInvite.Create(new FakeTimeProvider());
        var command = Command(_invites.Current.Code) with { Email = "user@example.com" };

        // When
        var result = await Handle(command);

        // Then
        result.Value.ShouldBe(_accounts.CreatedId);
        var (user, password) = _accounts.Created.ShouldHaveSingleItem();
        user.ShouldBe(new NewUser("tester_1", "Тестер", "user@example.com"));
        password.ShouldBe("Secret1!");
        _sessions.Started.ShouldBe([_accounts.CreatedId]);
    }

    [Fact]
    public async Task EmptyEmail_Registering_CreatesUserWithoutEmail()
    {
        // Given
        _invites.Current = RegistrationInvite.Create(new FakeTimeProvider());
        var command = Command(_invites.Current.Code) with { Email = string.Empty };

        // When
        await Handle(command);

        // Then
        _accounts.Created.ShouldHaveSingleItem().User.Email.ShouldBeNull();
    }

    [Fact]
    public async Task TakenLogin_Registering_ReturnsLoginTakenAndStartsNoSession()
    {
        // Given
        _invites.Current = RegistrationInvite.Create(new FakeTimeProvider());
        _accounts.Result = UserErrors.LoginTaken;

        // When
        var result = await Handle(Command(_invites.Current.Code));

        // Then
        result.FirstError.Code.ShouldBe("Identity.Login.Taken");
        result.FirstError.Type.ShouldBe(ErrorType.Conflict);
        _sessions.Started.ShouldBeEmpty();
    }

    static RegisterUserCommand Command(string inviteCode) =>
        new(inviteCode, Login: "tester_1", Password: "Secret1!", Nickname: "Тестер", Email: null);

    Task<ErrorOr<Guid>> Handle(RegisterUserCommand command) =>
        new RegisterUserCommandHandler(_invites, _accounts, _sessions).Handle(command, TestContext.Current.CancellationToken);

    sealed class FakeInvites : IRegistrationInvites
    {
        public RegistrationInvite? Current { get; set; }

        public Task<RegistrationInvite?> Find(CancellationToken cancellationToken) => Task.FromResult(Current);

        public void Add(RegistrationInvite invite) => Current = invite;

        public Task Save(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    sealed class FakeAccounts : IUserAccounts
    {
        public Guid CreatedId { get; } = Guid.CreateVersion7();

        public ErrorOr<Guid>? Result { get; set; }

        public List<(NewUser User, string Password)> Created { get; } = [];

        public Task<ErrorOr<Guid>> Create(NewUser user, string password, CancellationToken cancellationToken)
        {
            if (Result is { } result)
            {
                return Task.FromResult(result);
            }

            Created.Add((user, password));
            return Task.FromResult<ErrorOr<Guid>>(CreatedId);
        }

        public Task<UserDetails> GetDetails(Guid id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<PagedResult<UserSummary>> Find(
            string? search,
            IPagedQuery paging,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task ChangeNickname(Guid id, string nickname, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ErrorOr<Success>> ChangePassword(
            Guid id,
            string currentPassword,
            string newPassword,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    sealed class FakeSessions : IUserSessions
    {
        public List<Guid> Started { get; } = [];

        public Task<ErrorOr<Success>> Start(string login, string password, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task Start(Guid userId, CancellationToken cancellationToken)
        {
            Started.Add(userId);
            return Task.CompletedTask;
        }

        public Task Renew(Guid userId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task End(CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
