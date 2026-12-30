using BadCousins.Application.Booking;
using Microsoft.Extensions.DependencyInjection;

namespace BadCousins.Infrastructure.Tests.Persistence;

[Collection(DatabaseCollection.Name)]
public sealed class BookingRepositoryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly DateOnly _date = new(2031, 5, 10);
    private static readonly DateTime _cancelledAt = new(2031, 4, 1, 8, 30, 15);

    private readonly TestDatabase _database = fixture.Database;
    private readonly TestRows _rows = new(fixture.Database);
    private readonly AsyncServiceScope _scope = fixture.Database.CreateScope();
    private int _photographer;
    private int _other;

    private IBookingRepository Repository => GetRepository(_scope);

    public async Task InitializeAsync()
    {
        await _database.EmptyAsync();
        _photographer = await _rows.AddPhotographerAsync("First", "Tester");
        _other = await _rows.AddPhotographerAsync("Second", "Tester");
    }

    public async Task DisposeAsync() => await _scope.DisposeAsync();

    [Fact]
    public async Task ListPhotographers_leaves_out_the_excluded_one_in_the_order_they_were_added()
    {
        var last = await _rows.AddPhotographerAsync("Another", "Tester");

        Assert.Equal(
            [new(_photographer, "First Tester"), new(last, "Another Tester")],
            await Repository.ListPhotographersExceptAsync(_other, CancellationToken.None));
    }

    [Fact]
    public async Task ListEventTypes_lists_the_photographers_own_in_the_order_they_were_added()
    {
        var wedding = await _rows.AddEventTypeAsync(_photographer, "Wedding");
        var othersBaptism = await _rows.AddEventTypeAsync(_other, "Baptism");
        var baptism = await _rows.AddEventTypeAsync(_photographer, "Baptism", 3);
        var birthday = await _rows.AddEventTypeAsync(_photographer, "Birthday");
        await _rows.AddRateAsync(_photographer, birthday, 0m);
        await _rows.AddRateAsync(_other, othersBaptism, 5000m);
        await _rows.AddRateAsync(_photographer, wedding, 1234.50m);

        Assert.Equal(
            [new(wedding, "Wedding", 1234.50m, 2), new(baptism, "Baptism", null, 3), new(birthday, "Birthday", 0m, 2)],
            await Repository.ListEventTypesAsync(_photographer, CancellationToken.None));
    }

    [Fact]
    public async Task ListEventTypes_is_empty_when_only_another_photographer_has_some()
    {
        await _rows.AddEventTypeAsync(_other, "Wedding");

        Assert.Empty(await Repository.ListEventTypesAsync(_photographer, CancellationToken.None));
    }

    [Fact]
    public async Task ListTakenTimes_lists_the_photographers_own_between_the_dates_earliest_first()
    {
        var lastDate = _date.AddDays(2);
        await AddAsync(_photographer, lastDate, 9, 10);
        await AddAsync(_photographer, _date, 14, 16);
        await AddAsync(_photographer, _date, 9, 11);
        await AddAsync(_photographer, _date.AddDays(-1), 9, 10);
        await AddAsync(_photographer, lastDate.AddDays(1), 9, 10);
        await AddAsync(_photographer, _date, 12, 13, _cancelledAt);
        await AddAsync(_other, _date, 17, 18);

        Assert.Equal(
            [
                new(_date, new(9, 0), new(11, 0)),
                new(_date, new(14, 0), new(16, 0)),
                new(lastDate, new(9, 0), new(10, 0))
            ],
            await Repository.ListTakenTimesAsync(_photographer, _date, lastDate, CancellationToken.None));
    }

    [Fact]
    public async Task TryAdd_saves_the_customer_and_schedule_together()
    {
        var booking = new NewBooking(
            _date, new(10, 0), new(12, 0), _photographer, "Example", "Visitor", "visitor@example.com", "555-0100", "Wedding",
            1234.50m);

        Assert.True(await Repository.TryAddAsync(booking, CancellationToken.None));

        Assert.Equal(
            new SavedBooking(
                _photographer, _photographer, _date, new(10, 0), new(12, 0), "Example", "Visitor",
                "visitor@example.com", "555-0100", "Wedding", CancelledAt: null, ApprovedAt: null, Price: 1234.50m),
            await _rows.GetBookingAsync(Assert.Single(await _rows.ListBookingIdsAsync())));
        Assert.Equal(1, await _rows.CountCustomersAsync());
    }

    [Fact]
    public async Task TryAdd_saves_no_phone_event_type_or_price_when_there_is_none()
    {
        Assert.True(await Repository.TryAddAsync(CreateBooking(_photographer, _date, 10, 12), CancellationToken.None));

        var saved = await _rows.GetBookingAsync(Assert.Single(await _rows.ListBookingIdsAsync()));
        Assert.Null(saved.Price);
        Assert.Null(saved.Phone);
        Assert.Null(saved.EventType);
    }

    [Theory]
    [InlineData(10, 13)]
    [InlineData(11, 12)]
    [InlineData(9, 14)]
    [InlineData(9, 11)]
    [InlineData(12, 14)]
    [InlineData(9, 10)]
    [InlineData(13, 14)]
    public async Task TryAdd_saves_nothing_when_the_booking_overlaps_another_or_leaves_no_rest(int from, int to)
    {
        var existing = await AddAsync(_photographer, _date, 10, 13);

        Assert.False(
            await Repository.TryAddAsync(CreateBooking(_photographer, _date, from, to), CancellationToken.None));

        Assert.Equal([existing], await _rows.ListBookingIdsAsync());
        Assert.Equal(1, await _rows.CountCustomersAsync());
    }

    [Fact]
    public async Task TryAdd_saves_nothing_when_the_other_ends_near_midnight()
    {
        await AddAsync(_photographer, _date, 19, 23);

        Assert.False(
            await Repository.TryAddAsync(CreateBooking(_photographer, _date, 20, 21), CancellationToken.None));
    }

    [Theory]
    [InlineData(8, 9)]
    [InlineData(14, 15)]
    public async Task TryAdd_saves_the_booking_when_it_leaves_an_hour_of_rest(int from, int to)
    {
        await AddAsync(_photographer, _date, 10, 13);

        await AssertAddedAsync(CreateBooking(_photographer, _date, from, to));
    }

    [Fact]
    public async Task TryAdd_saves_the_booking_when_the_other_is_another_photographers()
    {
        await AddAsync(_other, _date, 10, 13);

        await AssertAddedAsync(CreateBooking(_photographer, _date, 10, 13));
    }

    [Fact]
    public async Task TryAdd_saves_the_booking_when_the_other_is_on_another_date()
    {
        await AddAsync(_photographer, _date.AddDays(1), 10, 13);

        await AssertAddedAsync(CreateBooking(_photographer, _date, 10, 13));
    }

    [Fact]
    public async Task TryAdd_saves_the_booking_when_the_other_is_cancelled()
    {
        await AddAsync(_photographer, _date, 10, 13, _cancelledAt);

        await AssertAddedAsync(CreateBooking(_photographer, _date, 10, 13));
    }

    [Theory]
    [InlineData(11, 13)]
    [InlineData(12, 14)]
    public async Task TryAdd_saves_only_one_booking_when_two_without_rest_between_them_arrive_together(
        int otherFrom, int otherTo)
    {
        await using var otherScope = _database.CreateScope();

        var added = await _database.RunTogetherAsync(
            () => Repository.TryAddAsync(CreateBooking(_photographer, _date, 10, 12), CancellationToken.None),
            () => GetRepository(otherScope).TryAddAsync(
                CreateBooking(_photographer, _date, otherFrom, otherTo), CancellationToken.None));

        Assert.Single(added, true);
        var saved = await _rows.GetBookingAsync(Assert.Single(await _rows.ListBookingIdsAsync()));
        Assert.Equal(added[0] ? new TimeOnly(10, 0) : new TimeOnly(otherFrom, 0), saved.From);
        Assert.Equal(1, await _rows.CountCustomersAsync());
    }

    private static IBookingRepository GetRepository(AsyncServiceScope scope) =>
        scope.ServiceProvider.GetRequiredService<IBookingRepository>();

    private static NewBooking CreateBooking(int photographerId, DateOnly date, int from, int to) =>
        new(date, new(from, 0), new(to, 0), photographerId, "Test", "Visitor", "visitor@example.com", null, null, null);

    private Task<int> AddAsync(int photographerId, DateOnly date, int from, int to, DateTime? cancelledAt = null) =>
        _rows.AddBookingAsync(photographerId, date, new(from, 0), new(to, 0), cancelledAt);

    /// <summary>Expects one booking to be stored already.</summary>
    private async Task AssertAddedAsync(NewBooking booking)
    {
        Assert.True(await Repository.TryAddAsync(booking, CancellationToken.None));
        Assert.Equal(2, (await _rows.ListBookingIdsAsync()).Count);
    }
}
