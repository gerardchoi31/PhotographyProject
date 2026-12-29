using BadCousins.Application.Booking;
using Microsoft.Extensions.DependencyInjection;

namespace BadCousins.Infrastructure.Tests.Persistence;

[Collection(DatabaseCollection.Name)]
public sealed class PhotographerBookingRepositoryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const int MissingBookingId = int.MaxValue;

    private static readonly DateOnly _date = new(2031, 5, 10);
    private static readonly DateTime _earlier = new(2031, 4, 1, 8, 30, 15);
    private static readonly DateTime _later = new(2031, 4, 2, 9, 45, 30);

    private readonly TestDatabase _database = fixture.Database;
    private readonly TestRows _rows = new(fixture.Database);
    private readonly AsyncServiceScope _scope = fixture.Database.CreateScope();
    private int _photographer;
    private int _other;

    private IPhotographerBookingRepository Repository => GetRepository(_scope);

    public async Task InitializeAsync()
    {
        await _database.EmptyAsync();
        _photographer = await _rows.AddPhotographerAsync();
        _other = await _rows.AddPhotographerAsync();
    }

    public async Task DisposeAsync() => await _scope.DisposeAsync();

    [Fact]
    public async Task ListFrom_lists_the_photographers_own_bookings_from_the_date_earliest_first()
    {
        await AddAsync(_photographer, _date.AddDays(-1), 9);
        var nextDay = await AddAsync(_photographer, _date.AddDays(1), 9);
        var afternoon = await AddAsync(_photographer, _date, 14);
        var morning = await AddAsync(_photographer, _date, 9);
        var alsoMorning = await AddAsync(_photographer, _date, 9);
        await AddAsync(_photographer, _date, 11, cancelledAt: _earlier);
        await AddAsync(_other, _date, 10);

        var bookings = await Repository.ListFromAsync(_photographer, _date, CancellationToken.None);

        Assert.Equal([morning, alsoMorning, afternoon, nextDay], bookings.Select(booking => booking.Id));
    }

    [Fact]
    public async Task ListBefore_lists_the_photographers_own_bookings_before_the_date_latest_first()
    {
        var twoDaysBefore = await AddAsync(_photographer, _date.AddDays(-2), 14);
        var morning = await AddAsync(_photographer, _date.AddDays(-1), 9);
        var alsoMorning = await AddAsync(_photographer, _date.AddDays(-1), 9);
        var afternoon = await AddAsync(_photographer, _date.AddDays(-1), 14);
        await AddAsync(_photographer, _date, 9);
        await AddAsync(_photographer, _date.AddDays(-1), 11, cancelledAt: _earlier);
        await AddAsync(_other, _date.AddDays(-1), 10);

        var bookings = await Repository.ListBeforeAsync(_photographer, _date, CancellationToken.None);

        Assert.Equal([afternoon, alsoMorning, morning, twoDaysBefore], bookings.Select(booking => booking.Id));
    }

    [Fact]
    public async Task ListCancelled_lists_the_photographers_own_cancelled_bookings_last_cancelled_first()
    {
        var first = await AddAsync(_photographer, _date.AddYears(1), 9, cancelledAt: _earlier);
        var last = await AddAsync(_photographer, _date.AddYears(-1), 9, cancelledAt: _later);
        var alsoFirst = await AddAsync(_photographer, _date, 9, cancelledAt: _earlier);
        await AddAsync(_photographer, _date, 11);
        await AddAsync(_other, _date, 10, cancelledAt: _later);

        var bookings = await Repository.ListCancelledAsync(_photographer, CancellationToken.None);

        Assert.Equal([last, alsoFirst, first], bookings.Select(booking => booking.Id));
    }

    [Fact]
    public async Task Lists_are_empty_when_only_another_photographer_has_bookings()
    {
        await AddAsync(_other, _date, 9);
        await AddAsync(_other, _date.AddDays(-1), 9);
        await AddAsync(_other, _date, 11, cancelledAt: _earlier);

        Assert.Empty(await Repository.ListFromAsync(_photographer, _date, CancellationToken.None));
        Assert.Empty(await Repository.ListBeforeAsync(_photographer, _date, CancellationToken.None));
        Assert.Empty(await Repository.ListCancelledAsync(_photographer, CancellationToken.None));
    }

    [Fact]
    public async Task Find_returns_the_photographers_own_booking_with_its_customer()
    {
        var id = await _rows.AddBookingAsync(
            _photographer, _date, new(9, 0), new(11, 0), cancelledAt: _later, approvedAt: _earlier,
            firstName: "Example", lastName: "Visitor", email: "visitor@example.com", phone: "555-0100");
        var withoutContact = await AddAsync(_photographer, _date, 14);

        Assert.Equal(
            new PhotographerBooking(
                id, _date, new(9, 0), new(11, 0), "Example Visitor", "visitor@example.com", "555-0100", _later, _earlier),
            await Repository.FindAsync(_photographer, id, CancellationToken.None));
        Assert.Equal(
            new PhotographerBooking(
                withoutContact, _date, new(14, 0), new(15, 0), "Test Customer", null, null, null, null),
            await Repository.FindAsync(_photographer, withoutContact, CancellationToken.None));
    }

    [Fact]
    public async Task Find_returns_null_when_the_booking_is_another_photographers_or_missing()
    {
        var id = await AddAsync(_other, _date, 9);

        Assert.Null(await Repository.FindAsync(_photographer, id, CancellationToken.None));
        Assert.Null(await Repository.FindAsync(_photographer, MissingBookingId, CancellationToken.None));
    }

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

    [Fact]
    public async Task Approve_marks_only_the_given_booking()
    {
        var id = await AddAsync(_photographer, _date, 9);
        var untouched = await AddAsync(_photographer, _date, 11);

        Assert.True(await Repository.ApproveAsync(_photographer, id, _earlier, CancellationToken.None));

        await AssertMarksAsync(id, cancelledAt: null, approvedAt: _earlier);
        await AssertMarksAsync(untouched, cancelledAt: null, approvedAt: null);
    }

    [Fact]
    public async Task Cancel_marks_only_the_given_booking_and_keeps_its_approval()
    {
        var id = await AddAsync(_photographer, _date, 9, approvedAt: _earlier);
        var untouched = await AddAsync(_photographer, _date, 11);

        Assert.True(await Repository.CancelAsync(_photographer, id, _later, CancellationToken.None));

        await AssertMarksAsync(id, cancelledAt: _later, approvedAt: _earlier);
        await AssertMarksAsync(untouched, cancelledAt: null, approvedAt: null);
    }

    [Fact]
    public async Task Approve_changes_nothing_when_the_booking_is_another_photographers_or_missing()
    {
        var id = await AddAsync(_other, _date, 9);

        Assert.False(await Repository.ApproveAsync(_photographer, id, _earlier, CancellationToken.None));
        Assert.False(await Repository.ApproveAsync(_photographer, MissingBookingId, _earlier, CancellationToken.None));

        await AssertMarksAsync(id, cancelledAt: null, approvedAt: null);
    }

    [Fact]
    public async Task Cancel_changes_nothing_when_the_booking_is_another_photographers_or_missing()
    {
        var id = await AddAsync(_other, _date, 9);

        Assert.False(await Repository.CancelAsync(_photographer, id, _earlier, CancellationToken.None));
        Assert.False(await Repository.CancelAsync(_photographer, MissingBookingId, _earlier, CancellationToken.None));

        await AssertMarksAsync(id, cancelledAt: null, approvedAt: null);
    }

    [Fact]
    public async Task Approve_changes_nothing_when_the_booking_is_cancelled()
    {
        var id = await AddAsync(_photographer, _date, 9, cancelledAt: _earlier);

        Assert.False(await Repository.ApproveAsync(_photographer, id, _later, CancellationToken.None));

        await AssertMarksAsync(id, cancelledAt: _earlier, approvedAt: null);
    }

    [Fact]
    public async Task Approve_keeps_the_first_time_when_repeated()
    {
        var id = await AddAsync(_photographer, _date, 9);

        Assert.True(await Repository.ApproveAsync(_photographer, id, _earlier, CancellationToken.None));
        Assert.False(await Repository.ApproveAsync(_photographer, id, _later, CancellationToken.None));

        await AssertMarksAsync(id, cancelledAt: null, approvedAt: _earlier);
    }

    [Fact]
    public async Task Cancel_keeps_the_first_time_when_repeated()
    {
        var id = await AddAsync(_photographer, _date, 9);

        Assert.True(await Repository.CancelAsync(_photographer, id, _earlier, CancellationToken.None));
        Assert.False(await Repository.CancelAsync(_photographer, id, _later, CancellationToken.None));

        await AssertMarksAsync(id, cancelledAt: _earlier, approvedAt: null);
    }

    [Fact]
    public async Task Approve_changes_the_booking_once_when_two_requests_arrive_together()
    {
        var id = await AddAsync(_photographer, _date, 9);
        await using var otherScope = _database.CreateScope();

        var changed = await _database.RunTogetherAsync(
            () => Repository.ApproveAsync(_photographer, id, _earlier, CancellationToken.None),
            () => GetRepository(otherScope).ApproveAsync(_photographer, id, _later, CancellationToken.None));

        Assert.Single(changed, true);
        await AssertMarksAsync(id, cancelledAt: null, approvedAt: changed[0] ? _earlier : _later);
    }

    [Fact]
    public async Task Cancel_changes_the_booking_once_when_two_requests_arrive_together()
    {
        var id = await AddAsync(_photographer, _date, 9);
        await using var otherScope = _database.CreateScope();

        var changed = await _database.RunTogetherAsync(
            () => Repository.CancelAsync(_photographer, id, _earlier, CancellationToken.None),
            () => GetRepository(otherScope).CancelAsync(_photographer, id, _later, CancellationToken.None));

        Assert.Single(changed, true);
        await AssertMarksAsync(id, cancelledAt: changed[0] ? _earlier : _later, approvedAt: null);
    }

    private static IPhotographerBookingRepository GetRepository(AsyncServiceScope scope) =>
        scope.ServiceProvider.GetRequiredService<IPhotographerBookingRepository>();

    /// <summary>Adds a booking of one hour.</summary>
    private Task<int> AddAsync(
        int photographerId, DateOnly date, int hour, DateTime? cancelledAt = null, DateTime? approvedAt = null) =>
        _rows.AddBookingAsync(photographerId, date, new(hour, 0), new(hour + 1, 0), cancelledAt, approvedAt);

    private async Task AssertMarksAsync(int bookingId, DateTime? cancelledAt, DateTime? approvedAt)
    {
        var booking = await _rows.GetBookingAsync(bookingId);

        Assert.Equal(cancelledAt, booking.CancelledAt);
        Assert.Equal(approvedAt, booking.ApprovedAt);
    }
}
