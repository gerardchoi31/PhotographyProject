namespace BadCousins.Application.Accounts;

public interface IAccountRepository
{
    Task<PhotographerAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken);

    Task<PhotographerAccount?> FindByIdAsync(int photographerId, CancellationToken cancellationToken);

    Task SavePasswordAsync(
        int photographerId, string passwordHash, bool mustChangePassword, CancellationToken cancellationToken);
}
