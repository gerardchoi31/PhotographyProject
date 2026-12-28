using BadCousins.Application.Accounts;
using BadCousins.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BadCousins.Infrastructure.Persistence;

internal sealed class AccountRepository(PhotographyDbContext db) : IAccountRepository
{
    public Task<PhotographerAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken) =>
        FindAsync(db.Photographers.Where(p => p.Email == email), cancellationToken);

    public Task<PhotographerAccount?> FindByIdAsync(int photographerId, CancellationToken cancellationToken) =>
        FindAsync(db.Photographers.Where(p => p.Id == photographerId), cancellationToken);

    public Task SavePasswordAsync(
        int photographerId, string passwordHash, bool mustChangePassword, CancellationToken cancellationToken) =>
        db.Photographers
            .Where(p => p.Id == photographerId)
            .ExecuteUpdateAsync(
                update => update
                    .SetProperty(p => p.PasswordHash, passwordHash)
                    .SetProperty(p => p.MustChangePassword, mustChangePassword),
                cancellationToken);

    private static Task<PhotographerAccount?> FindAsync(
        IQueryable<Photographer> photographers, CancellationToken cancellationToken) =>
        photographers
            .Select(p => new PhotographerAccount(
                p.Id, p.FirstName + " " + p.LastName, p.PasswordHash, p.MustChangePassword))
            .SingleOrDefaultAsync(cancellationToken);
}
