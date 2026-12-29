using BadCousins.Application.Accounts;
using Microsoft.Extensions.DependencyInjection;

namespace BadCousins.Infrastructure.Tests.Persistence;

[Collection(DatabaseCollection.Name)]
public sealed class AccountRepositoryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string Email = "first@example.com";
    private const string Hash = "made-up hash";

    private readonly TestDatabase _database = fixture.Database;
    private readonly TestRows _rows = new(fixture.Database);
    private readonly AsyncServiceScope _scope = fixture.Database.CreateScope();
    private int _first;
    private int _second;

    private IAccountRepository Repository => _scope.ServiceProvider.GetRequiredService<IAccountRepository>();

    public async Task InitializeAsync()
    {
        await _database.EmptyAsync();
        _first = await _rows.AddPhotographerAsync(
            "First", "Tester", Email, passwordHash: Hash, mustChangePassword: true);
        _second = await _rows.AddPhotographerAsync("Second", "Tester", "second@example.com");
    }

    public async Task DisposeAsync() => await _scope.DisposeAsync();

    [Theory]
    [InlineData(Email)]
    [InlineData("FIRST@Example.com")]
    public async Task FindByEmail_returns_the_photographer_whatever_the_capitals(string email) =>
        Assert.Equal(
            new PhotographerAccount(_first, "First Tester", Hash, MustChangePassword: true),
            await Repository.FindByEmailAsync(email, CancellationToken.None));

    [Fact]
    public async Task FindById_returns_the_photographer() =>
        Assert.Equal(
            new PhotographerAccount(_second, "Second Tester", PasswordHash: null, MustChangePassword: false),
            await Repository.FindByIdAsync(_second, CancellationToken.None));

    [Fact]
    public async Task Find_returns_null_when_the_photographer_is_missing()
    {
        Assert.Null(await Repository.FindByEmailAsync("missing@example.com", CancellationToken.None));
        Assert.Null(await Repository.FindByIdAsync(int.MaxValue, CancellationToken.None));
    }

    [Fact]
    public async Task SavePassword_changes_only_the_given_photographer()
    {
        await Repository.SavePasswordAsync(_first, "new made-up hash", mustChangePassword: false, CancellationToken.None);

        Assert.Equal(
            new PhotographerAccount(_first, "First Tester", "new made-up hash", MustChangePassword: false),
            await Repository.FindByIdAsync(_first, CancellationToken.None));
        Assert.Equal(
            new PhotographerAccount(_second, "Second Tester", PasswordHash: null, MustChangePassword: false),
            await Repository.FindByIdAsync(_second, CancellationToken.None));
    }
}
