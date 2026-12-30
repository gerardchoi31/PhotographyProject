using BadCousins.Application.Faq;
using Microsoft.Extensions.DependencyInjection;

namespace BadCousins.Infrastructure.Tests.Persistence;

[Collection(DatabaseCollection.Name)]
public sealed class FaqRepositoryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private readonly TestDatabase _database = fixture.Database;
    private readonly TestRows _rows = new(fixture.Database);
    private readonly AsyncServiceScope _scope = fixture.Database.CreateScope();

    private IFaqRepository Repository => _scope.ServiceProvider.GetRequiredService<IFaqRepository>();

    public Task InitializeAsync() => _database.EmptyAsync();

    public async Task DisposeAsync() => await _scope.DisposeAsync();

    [Fact]
    public async Task ListPhotographers_leaves_out_the_excluded_one_in_the_order_they_were_added()
    {
        await _rows.AddPhotographerAsync("Second", "Added", location: " Example City ");
        var excluded = await _rows.AddPhotographerAsync("Excluded", "Person", location: "Another Town");
        await _rows.AddPhotographerAsync("A", "Later");
        await _rows.AddEventTypeAsync(excluded, "Wedding");

        var photographers = await Repository.ListPhotographersExceptAsync(excluded, CancellationToken.None);

        Assert.Equal(["Second Added", "A Later"], photographers.Select(photographer => photographer.Name));
        Assert.Equal([" Example City ", null], photographers.Select(photographer => photographer.Location));
        Assert.All(photographers, photographer => Assert.Empty(photographer.EventTypes));
    }

    [Fact]
    public async Task ListPhotographers_gives_each_their_own_event_types_and_prices_in_the_order_they_were_added()
    {
        var first = await _rows.AddPhotographerAsync();
        var second = await _rows.AddPhotographerAsync();
        var secondsWedding = await _rows.AddEventTypeAsync(second, "Wedding");
        var wedding = await _rows.AddEventTypeAsync(first, "Wedding");
        var baptism = await _rows.AddEventTypeAsync(first, "Baptism", 3);
        await _rows.AddRateAsync(second, secondsWedding, 28000m);
        await _rows.AddRateAsync(first, wedding, 1234.50m);

        var photographers = await Repository.ListPhotographersExceptAsync(int.MaxValue, CancellationToken.None);

        Assert.Equal(2, photographers.Count);
        Assert.Equal(
            [new(wedding, "Wedding", 1234.50m, 2), new(baptism, "Baptism", null, 3)], photographers[0].EventTypes);
        Assert.Equal([new(secondsWedding, "Wedding", 28000m, 2)], photographers[1].EventTypes);
    }
}
