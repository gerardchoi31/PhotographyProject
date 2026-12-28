using BadCousins.Application.Accounts;

namespace BadCousins.Application.Tests.Accounts;

public sealed class AccountServiceTests
{
    private const string Email = "second@example.com";
    private const string Temporary = "temporary words";
    private const string Chosen = "my own chosen words";

    private readonly FakeAccountRepository _repository = new();
    private readonly FakePasswordHasher _hasher = new();
    private readonly AccountService _service;

    public AccountServiceTests() => _service = new AccountService(_repository, _hasher);

    [Fact]
    public async Task SignIn_returns_the_photographer_when_the_password_is_right()
    {
        await SetTemporaryAsync();

        var session = await SignInAsync(" second@example.com ", Temporary);

        Assert.Equal((2, "Second Tester"), (session?.PhotographerId, session?.Name));
    }

    [Theory]
    [InlineData(Email, "another password")]
    [InlineData("unknown@example.com", Temporary)]
    [InlineData("no-password@example.com", Temporary)]
    public async Task SignIn_returns_null_after_one_password_check_when_the_details_are_wrong(
        string email, string password)
    {
        await SetTemporaryAsync();

        Assert.Null(await SignInAsync(email, password));
        Assert.Equal(1, _hasher.Checks);
    }

    [Theory]
    [InlineData(null, Temporary)]
    [InlineData(" ", Temporary)]
    [InlineData(Email, null)]
    public async Task SignIn_returns_null_when_something_is_missing(string? email, string? password)
    {
        await SetTemporaryAsync();

        Assert.Null(await SignInAsync(email, password));
    }

    [Fact]
    public async Task SignIn_checks_no_password_when_it_is_too_long()
    {
        Assert.Null(await SignInAsync(Email, new string('a', 129)));
        Assert.Equal(0, _hasher.Checks);
    }

    [Fact]
    public async Task Photographer_must_change_a_temporary_password_but_not_their_own()
    {
        await SetTemporaryAsync();
        Assert.True((await SignInAsync(Email, Temporary))?.MustChangePassword);

        var changed = await ChangeAsync(new(Temporary, Chosen, Chosen));

        Assert.Empty(changed.Errors);
        Assert.False(changed.Session?.MustChangePassword);
        Assert.Null(await SignInAsync(Email, Temporary));
        Assert.Equal(changed.Session, await SignInAsync(Email, Chosen));
    }

    [Fact]
    public async Task IsCurrent_is_false_for_other_sessions_when_the_password_changes()
    {
        await SetTemporaryAsync();
        var old = await SignInAsync(Email, Temporary);
        Assert.True(await IsCurrentAsync(old));

        var changed = await ChangeAsync(new(Temporary, Chosen, Chosen));

        Assert.False(await IsCurrentAsync(old));
        Assert.True(await IsCurrentAsync(changed.Session));
    }

    [Fact]
    public async Task IsCurrent_is_false_when_the_same_password_is_set_again()
    {
        await SetTemporaryAsync();
        var old = await SignInAsync(Email, Temporary);

        await SetTemporaryAsync();

        Assert.False(await IsCurrentAsync(old));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(99)]
    public async Task IsCurrent_is_false_when_the_photographer_has_no_password_or_is_unknown(int photographerId) =>
        Assert.False(await IsCurrentAsync(new(photographerId, "Tester", "stamp", false)));

    [Theory]
    [InlineData(null, Chosen, Chosen, "CurrentPassword")]
    [InlineData("another password", Chosen, Chosen, "CurrentPassword")]
    [InlineData(Temporary, null, null, "NewPassword")]
    [InlineData(Temporary, "             ", "             ", "NewPassword")]
    [InlineData(Temporary, "elevenchars", "elevenchars", "NewPassword")]
    [InlineData(Temporary, Temporary, Temporary, "NewPassword")]
    [InlineData(Temporary, Chosen, "something else here", "ConfirmPassword")]
    [InlineData(Temporary, Chosen, null, "ConfirmPassword")]
    public async Task ChangePassword_saves_nothing_when_an_entry_is_wrong(
        string? current, string? chosen, string? confirm, string expectedField)
    {
        await SetTemporaryAsync();

        var result = await ChangeAsync(new(current, chosen, confirm));

        Assert.Equal(expectedField, Assert.Single(result.Errors).Field);
        Assert.Null(result.Session);
        Assert.True((await SignInAsync(Email, Temporary))?.MustChangePassword);
    }

    [Fact]
    public async Task ChangePassword_saves_nothing_when_the_photographer_is_unknown()
    {
        var result = await _service.ChangePasswordAsync(99, new(Temporary, Chosen, Chosen), CancellationToken.None);

        Assert.Equal("CurrentPassword", Assert.Single(result.Errors).Field);
        Assert.Null(result.Session);
    }

    [Theory]
    [InlineData(12)]
    [InlineData(128)]
    public async Task Passwords_are_accepted_at_the_shortest_and_longest_lengths(int length) =>
        Assert.Empty(await SetTemporaryAsync(Email, new string('a', length)));

    [Theory]
    [InlineData(Email, null, "password")]
    [InlineData(Email, "elevenchars", "password")]
    [InlineData("unknown@example.com", Temporary, "email")]
    [InlineData(null, Temporary, "email")]
    public async Task SetTemporaryPassword_returns_an_error_when_an_entry_is_wrong(
        string? email, string? password, string expectedField)
    {
        Assert.Equal(expectedField, Assert.Single(await SetTemporaryAsync(email, password)).Field);
        Assert.Null(await SignInAsync(Email, Temporary));
    }

    [Fact]
    public async Task SetTemporaryPassword_refuses_the_password_when_it_is_too_long() =>
        Assert.Equal("password", Assert.Single(await SetTemporaryAsync(Email, new string('a', 129))).Field);

    private Task<PhotographerSession?> SignInAsync(string? email, string? password) =>
        _service.SignInAsync(email, password, CancellationToken.None);

    private Task<bool> IsCurrentAsync(PhotographerSession? session) =>
        _service.IsCurrentAsync(session!, CancellationToken.None);

    private Task<PasswordChangeResult> ChangeAsync(PasswordChange change) =>
        _service.ChangePasswordAsync(2, change, CancellationToken.None);

    private Task<IReadOnlyList<AccountError>> SetTemporaryAsync(string? email = Email, string? password = Temporary) =>
        _service.SetTemporaryPasswordAsync(email, password, CancellationToken.None);

    private sealed class FakeAccountRepository : IAccountRepository
    {
        private readonly Dictionary<string, PhotographerAccount> _accounts = new()
        {
            [Email] = new(2, "Second Tester", null, false),
            ["no-password@example.com"] = new(3, "Third Tester", null, false)
        };

        public Task<PhotographerAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken) =>
            Task.FromResult(_accounts.GetValueOrDefault(email));

        public Task<PhotographerAccount?> FindByIdAsync(int photographerId, CancellationToken cancellationToken) =>
            Task.FromResult(_accounts.Values.SingleOrDefault(account => account.Id == photographerId));

        public Task SavePasswordAsync(
            int photographerId, string passwordHash, bool mustChangePassword, CancellationToken cancellationToken)
        {
            var (email, account) = _accounts.Single(entry => entry.Value.Id == photographerId);
            _accounts[email] = account with { PasswordHash = passwordHash, MustChangePassword = mustChangePassword };
            return Task.CompletedTask;
        }
    }

    private sealed class FakePasswordHasher : IPasswordHasher
    {
        private int _salt;

        public int Checks { get; private set; }

        public string Hash(string password) => $"{++_salt}:{password}";

        public bool Verify(string? hash, string password)
        {
            Checks++;
            return hash?.Split(':')[1] == password;
        }
    }
}
