using BadCousins.Application.Accounts;

namespace BadCousins.Web.Tests.Fakes;

internal sealed class FakeAccountRepository : IAccountRepository
{
    private readonly Dictionary<string, PhotographerAccount> _accounts;

    public FakeAccountRepository(IPasswordHasher hasher)
    {
        var hash = hasher.Hash(FakePhotographer.Password);
        _accounts = FakePhotographer.All.ToDictionary(
            photographer => photographer.Email,
            photographer => new PhotographerAccount(
                photographer.Id, photographer.Name, hash, photographer.MustChangePassword));
    }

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
