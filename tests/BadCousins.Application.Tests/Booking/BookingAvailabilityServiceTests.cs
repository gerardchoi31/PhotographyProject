using System.Globalization;
using BadCousins.Application.Booking;
using BadCousins.Domain.Entities;

namespace BadCousins.Application.Tests.Booking;

public sealed class BookingAvailabilityServiceTests
{
    private static readonly DateOnly _today = new(2026, 6, 15);
    private static readonly DateOnly _tomorrow = _today.AddDays(1);

    private readonly FakeTimeProvider _time = new();
    private readonly FakeBookingRepository _repository = new();
    private readonly BookingAvailabilityService _service;

    public BookingAvailabilityServiceTests() =>
        _service = new BookingAvailabilityService(_repository, new BookingTimeService(_time));

    [Fact]
    public async Task GetAvailability_offers_every_hour_when_nothing_is_booked()
    {
        var availability = await GetAsync(2, _tomorrow);

        Assert.Equal(Enumerable.Range(9, 12), FreeIn(availability.StartHours));
        Assert.Empty(availability.FullyBookedDates);
        Assert.False(availability.HasTodayPassed);
        Assert.Equal(_tomorrow, availability.Date);
    }

    [Theory]
    [InlineData("14:00", "16:00", new[] { 13, 14, 15, 16 })]
    [InlineData("14:30", "15:30", new[] { 13, 14, 15, 16 })]
    [InlineData("14:15", "14:45", new[] { 13, 14, 15 })]
    [InlineData("09:00", "10:00", new[] { 9, 10 })]
    [InlineData("20:00", "21:00", new[] { 19, 20 })]
    [InlineData("19:00", "23:30", new[] { 18, 19, 20 })]
    [InlineData("07:00", "09:30", new[] { 9, 10 })]
    [InlineData("07:00", "09:00", new[] { 9 })]
    [InlineData("06:00", "08:00", new int[0])]
    [InlineData("21:00", "23:00", new[] { 20 })]
    [InlineData("22:00", "23:00", new int[0])]
    public async Task GetAvailability_takes_every_hour_that_a_booking_overlaps_or_needs_for_rest(string from, string to, int[] expected)
    {
        Add(2, _tomorrow, from, to);

        var availability = await GetAsync(2, _tomorrow);

        Assert.Equal(expected, TakenIn(availability.StartHours));
    }

    [Theory]
    [InlineData(1, new[] { 13, 14, 15, 16 }, new int[0])]
    [InlineData(2, new[] { 12, 13, 14, 15, 16 }, new[] { 20 })]
    [InlineData(4, new[] { 10, 11, 12, 13, 14, 15, 16 }, new[] { 18, 19, 20 })]
    public async Task GetAvailability_crosses_out_each_start_that_the_whole_event_does_not_fit(
        int hours, int[] taken, int[] tooLate)
    {
        Add(2, _tomorrow, "14:00", "16:00");

        var availability = await GetAsync(2, _tomorrow, hours: hours);

        Assert.Equal(taken, TakenIn(availability.StartHours));
        Assert.Equal(tooLate, HoursIn(availability.StartHours, HourState.EndsTooLate));
    }

    [Fact]
    public async Task GetAvailability_offers_only_nine_am_when_the_event_lasts_twelve_hours()
    {
        Add(2, _tomorrow.AddDays(1), "20:00", "21:00");

        var availability = await GetAsync(2, _tomorrow, 9, 12);

        Assert.Equal([9], FreeIn(availability.StartHours));
        Assert.Equal(Hour(9), availability.From);
        Assert.Equal([_tomorrow.AddDays(1)], availability.FullyBookedDates);
    }

    [Fact]
    public async Task GetAvailability_uses_two_hours_when_the_photographer_has_no_event_types()
    {
        var availability = await GetAsync(new BookingChoice(2, [], null, _tomorrow, null));

        Assert.Equal(Enumerable.Range(9, 11), FreeIn(availability.StartHours));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(99)]
    public async Task GetAvailability_uses_the_shortest_event_type_until_one_of_the_photographers_is_chosen(int? eventTypeId)
    {
        BookingEventType[] eventTypes = [new(1, "Wedding", null, 5), new(2, "Baptism", null, 3)];

        var availability = await GetAsync(new BookingChoice(2, eventTypes, eventTypeId, _tomorrow, null));

        Assert.Equal(Enumerable.Range(9, 10), FreeIn(availability.StartHours));
    }

    [Fact]
    public async Task GetAvailability_keeps_the_hour_free_when_it_leaves_rest_between_two_bookings()
    {
        Add(2, _tomorrow, "10:00", "12:00");
        Add(2, _tomorrow, "12:00", "13:00");
        Add(2, _tomorrow, "16:00", "17:00");

        var availability = await GetAsync(2, _tomorrow, 14);

        Assert.Equal([9, 10, 11, 12, 13, 15, 16, 17], TakenIn(availability.StartHours));
        Assert.Equal(Hour(14), availability.From);
    }

    [Fact]
    public async Task GetAvailability_takes_nothing_the_next_day_when_a_booking_ends_at_closing_time()
    {
        Add(2, _tomorrow, "19:00", "21:00");

        Assert.Empty(TakenIn((await GetAsync(2, _tomorrow.AddDays(1))).StartHours));
    }

    [Theory]
    [InlineData("14:00", "16:00", "20:00", "21:00")]
    [InlineData("09:00", "10:00", "13:00", "14:00")]
    [InlineData("10:30", "11:15", "19:00", "23:30")]
    public async Task GetAvailability_offers_a_time_only_when_saving_accepts_it(
        string firstFrom, string firstTo, string secondFrom, string secondTo)
    {
        Add(2, _tomorrow, firstFrom, firstTo);
        Add(2, _tomorrow, secondFrom, secondTo);

        for (var from = 9; from <= 20; from++)
        {
            for (var to = from + 1; to <= 21; to++)
            {
                var availability = await GetAsync(2, _tomorrow, from, to - from);

                Assert.Equal((from, to, IsAccepted(from, to)), (from, to, availability.From == Hour(from)));
            }
        }
    }

    [Fact]
    public async Task GetAvailability_ignores_bookings_for_another_photographer_or_date()
    {
        Add(3, _tomorrow, "09:00", "21:00");
        Add(2, _today.AddDays(2), "09:00", "12:00");

        var availability = await GetAsync(2, _tomorrow);

        Assert.Empty(TakenIn(availability.StartHours));
        Assert.Empty(availability.FullyBookedDates);
    }

    [Fact]
    public async Task GetAvailability_frees_the_hours_when_the_booking_there_is_cancelled()
    {
        Add(2, _tomorrow, "09:00", "21:00", cancelledAt: new DateTime(2026, 6, 14, 12, 0, 0));

        var availability = await GetAsync(2, _tomorrow);

        Assert.Empty(TakenIn(availability.StartHours));
        Assert.Empty(availability.FullyBookedDates);
    }

    [Fact]
    public async Task GetAvailability_takes_nothing_when_no_photographer_is_chosen()
    {
        Add(2, _tomorrow, "09:00", "21:00");

        var availability = await GetAsync(null, _tomorrow);

        Assert.Empty(TakenIn(availability.StartHours));
        Assert.Empty(availability.FullyBookedDates);
    }

    [Theory]
    [InlineData("09:00", "21:00")]
    [InlineData("09:00", "20:00")]
    [InlineData("10:00", "20:00")]
    public async Task GetAvailability_marks_a_date_fully_booked_when_one_booking_fills_it(string from, string to)
    {
        Add(2, _tomorrow, from, to);

        Assert.Equal([_tomorrow], (await GetAsync(2)).FullyBookedDates);
    }

    [Fact]
    public async Task GetAvailability_marks_a_date_fully_booked_only_when_several_bookings_fill_it()
    {
        Add(2, _tomorrow, "09:00", "12:00");
        Add(2, _tomorrow, "15:00", "20:00");

        Assert.Empty((await GetAsync(2)).FullyBookedDates);

        Add(2, _tomorrow, "13:00", "14:00");

        Assert.Equal([_tomorrow], (await GetAsync(2)).FullyBookedDates);
    }

    [Fact]
    public async Task GetAvailability_selects_nothing_when_the_date_is_fully_booked()
    {
        Add(2, _tomorrow, "09:00", "21:00");

        var availability = await GetAsync(2, _tomorrow, 14);

        Assert.Null(availability.Date);
        Assert.Null(availability.From);
        Assert.Equal(12, TakenIn(availability.StartHours).Count);
    }

    [Theory]
    [InlineData(14, 0, 9, 5)]
    [InlineData(14, 1, 9, 6)]
    [InlineData(8, 59, 9, 0)]
    public async Task GetAvailability_passes_only_the_hours_that_started_before_now(
        int hour, int minute, int firstPassed, int passedCount)
    {
        _time.UtcNow = At(hour, minute);

        var availability = await GetAsync(null, _today);

        Assert.Equal(Enumerable.Range(firstPassed, passedCount), HoursIn(availability.StartHours, HourState.Passed));
        Assert.Empty(HoursIn((await GetAsync(null, _tomorrow)).StartHours, HourState.Passed));
    }

    [Fact]
    public async Task GetAvailability_marks_today_fully_booked_when_the_hours_left_are_taken()
    {
        _time.UtcNow = At(18, 30);
        Add(2, _today, "19:00", "21:00");

        var availability = await GetAsync(2, _today);

        Assert.Equal([_today], availability.FullyBookedDates);
        Assert.False(availability.HasTodayPassed);
        Assert.Null(availability.Date);
    }

    [Fact]
    public async Task GetAvailability_says_today_has_passed_when_every_hour_has_started()
    {
        _time.UtcNow = At(20, 1);
        Add(2, _today, "09:00", "21:00");

        var availability = await GetAsync(2, _today);

        Assert.True(availability.HasTodayPassed);
        Assert.Empty(availability.FullyBookedDates);
        Assert.Null(availability.Date);
    }

    [Fact]
    public async Task GetAvailability_says_today_has_passed_when_the_hours_left_are_too_late_for_the_event()
    {
        _time.UtcNow = At(18, 1);

        var availability = await GetAsync(2, _today, hours: 3);

        Assert.True(availability.HasTodayPassed);
        Assert.Empty(availability.FullyBookedDates);
        Assert.Null(availability.Date);
    }

    [Theory]
    [InlineData(12, 2, 12)]
    [InlineData(12, 3, null)]
    [InlineData(17, 1, null)]
    [InlineData(18, 3, 18)]
    [InlineData(18, 4, null)]
    [InlineData(8, 1, null)]
    public async Task GetAvailability_keeps_the_requested_start_only_when_the_event_fits(int from, int hours, int? expected)
    {
        Add(2, _tomorrow, "15:00", "17:00");

        Assert.Equal(expected, (await GetAsync(2, _tomorrow, from, hours)).From?.Hour);
    }

    [Theory]
    [InlineData("2026-06-14")]
    [InlineData("2026-08-01")]
    public async Task GetAvailability_offers_every_hour_when_the_date_is_past_or_not_in_the_calendar(string date)
    {
        var availability = await GetAsync(2, DateOnly.Parse(date, CultureInfo.InvariantCulture));

        Assert.Null(availability.Date);
        Assert.Equal(12, FreeIn(availability.StartHours).Count);
    }

    [Fact]
    public async Task GetAvailability_loads_all_the_months_at_once()
    {
        await GetAsync(2, _tomorrow);

        Assert.Equal((_today, new DateOnly(2026, 7, 31)), Assert.Single(_repository.Requests));
    }

    private Task<BookingAvailability> GetAsync(
        int? photographerId, DateOnly? date = null, int? from = null, int hours = 1) =>
        GetAsync(new BookingChoice(photographerId, [new(1, "Wedding", null, hours)], 1, date, Hour(from)));

    private Task<BookingAvailability> GetAsync(BookingChoice choice) =>
        _service.GetAvailabilityAsync(
            new BookingCalendarService(_time).GetCalendar(null, null), choice, CancellationToken.None);

    private void Add(int photographerId, DateOnly date, string from, string to, DateTime? cancelledAt = null) =>
        _repository.Schedules.Add(new Schedule
        {
            PhotographerId = photographerId,
            Date = date,
            StartTime = TimeOnly.Parse(from),
            EndTime = TimeOnly.Parse(to),
            CancelledAt = cancelledAt
        });

    private bool IsAccepted(int from, int to) =>
        !_repository.Schedules.AsQueryable()
            .OverlappingWith(new NewBooking(
                _tomorrow, new(from, 0), new(to, 0), 2, "Test", "Visitor", "visitor@example.com", null, null, null))
            .Any();

    private static List<int> FreeIn(IReadOnlyList<BookingHour> hours) => HoursIn(hours, HourState.Free);

    private static List<int> TakenIn(IReadOnlyList<BookingHour> hours) => HoursIn(hours, HourState.Taken);

    private static List<int> HoursIn(IReadOnlyList<BookingHour> hours, HourState state) =>
        hours.Where(hour => hour.State == state).Select(hour => hour.Time.Hour).ToList();

    private static TimeOnly? Hour(int? hour) => hour is { } value ? new TimeOnly(value, 0) : null;

    private static DateTimeOffset At(int hour, int minute) => new(_today, new TimeOnly(hour, minute), TimeSpan.Zero);

    private sealed class FakeBookingRepository : IBookingRepository
    {
        public List<Schedule> Schedules { get; } = [];

        public List<(DateOnly FirstDate, DateOnly LastDate)> Requests { get; } = [];

        public Task<IReadOnlyList<TakenTime>> ListTakenTimesAsync(
            int photographerId, DateOnly firstDate, DateOnly lastDate, CancellationToken cancellationToken)
        {
            Requests.Add((firstDate, lastDate));

            return Task.FromResult<IReadOnlyList<TakenTime>>(
                Schedules.AsQueryable()
                    .TakingUpTimeOf(photographerId)
                    .Where(schedule => schedule.Date >= firstDate && schedule.Date <= lastDate)
                    .Select(schedule => new TakenTime(schedule.Date, schedule.StartTime, schedule.EndTime))
                    .ToList());
        }

        public Task<IReadOnlyList<BookingPhotographer>> ListPhotographersExceptAsync(
            int photographerId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<BookingEventType>> ListEventTypesAsync(
            int photographerId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> TryAddAsync(NewBooking booking, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class FakeTimeProvider : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; } = new(2026, 6, 15, 8, 0, 0, TimeSpan.Zero);

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => UtcNow;
    }
}
