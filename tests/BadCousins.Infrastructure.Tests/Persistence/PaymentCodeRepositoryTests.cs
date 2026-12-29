using BadCousins.Application.Booking;
using Microsoft.Extensions.DependencyInjection;

namespace BadCousins.Infrastructure.Tests.Persistence;

[Collection(DatabaseCollection.Name)]
public sealed class PaymentCodeRepositoryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private readonly TestDatabase _database = fixture.Database;
    private readonly TestRows _rows = new(fixture.Database);
    private readonly AsyncServiceScope _scope = fixture.Database.CreateScope();

    private IPaymentCodeRepository Repository => _scope.ServiceProvider.GetRequiredService<IPaymentCodeRepository>();

    public Task InitializeAsync() => _database.EmptyAsync();

    public async Task DisposeAsync() => await _scope.DisposeAsync();

    [Fact]
    public async Task List_returns_only_the_given_photographers_codes_oldest_first()
    {
        var photographer = await _rows.AddPhotographerAsync();
        var other = await _rows.AddPhotographerAsync();
        await _rows.AddQRCodeAsync(photographer, "Zebra Pay", "First Account", [1, 2]);
        await _rows.AddQRCodeAsync(other, "Other Pay", "Other Account", [9]);
        await _rows.AddQRCodeAsync(photographer, "Alpha Pay", "Second Account", [3]);

        Assert.Equivalent(
            new PaymentCode[] { new("Zebra Pay", "First Account", [1, 2]), new("Alpha Pay", "Second Account", [3]) },
            await Repository.ListAsync(photographer, CancellationToken.None),
            strict: true);
        Assert.Equal(
            ["First Account", "Second Account"],
            (await Repository.ListAsync(photographer, CancellationToken.None)).Select(code => code.AccountName));
    }

    [Fact]
    public async Task List_is_empty_when_the_photographer_has_no_code() =>
        Assert.Empty(await Repository.ListAsync(await _rows.AddPhotographerAsync(), CancellationToken.None));
}
