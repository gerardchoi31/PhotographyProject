using BadCousins.Application.Booking;
using Microsoft.Extensions.DependencyInjection;

namespace BadCousins.Infrastructure.Tests.Persistence;

[Collection(DatabaseCollection.Name)]
public sealed class PhotographerContactRepositoryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private readonly TestDatabase _database = fixture.Database;
    private readonly TestRows _rows = new(fixture.Database);
    private readonly AsyncServiceScope _scope = fixture.Database.CreateScope();

    private IPhotographerContactRepository Repository =>
        _scope.ServiceProvider.GetRequiredService<IPhotographerContactRepository>();

    public async Task InitializeAsync() => await _database.EmptyAsync();

    public async Task DisposeAsync() => await _scope.DisposeAsync();

    [Fact]
    public async Task GetPhotographer_returns_only_the_given_photographers_contact_details()
    {
        var id = await _rows.AddPhotographerAsync("Example", "Person", "person@example.com", "555-0101");
        var withoutPhone = await _rows.AddPhotographerAsync("No", "Phone", "no-phone@example.com");

        Assert.Equal(
            new PhotographerContact("Example Person", "person@example.com", "555-0101"),
            await Repository.GetPhotographerAsync(id, CancellationToken.None));
        Assert.Equal(
            new PhotographerContact("No Phone", "no-phone@example.com", null),
            await Repository.GetPhotographerAsync(withoutPhone, CancellationToken.None));
    }
}
