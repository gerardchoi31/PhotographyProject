using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BadCousins.Infrastructure.Tests.Persistence;

/// <summary>Checks the rules in create_tables.sql, which also hold for rows added without the site.</summary>
[Collection(DatabaseCollection.Name)]
public sealed class TableRulesTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private readonly TestDatabase _database = fixture.Database;
    private readonly TestRows _rows = new(fixture.Database);
    private int _photographer;
    private int _other;

    public async Task InitializeAsync()
    {
        await _database.EmptyAsync();
        _photographer = await _rows.AddPhotographerAsync(email: "first@example.com");
        _other = await _rows.AddPhotographerAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public Task Email_is_refused_when_another_photographer_has_it() =>
        AssertRefusedAsync("UQ_Photographers_Email", () => _rows.AddPhotographerAsync(email: "first@example.com"));

    [Fact]
    public async Task Event_type_is_refused_only_when_the_same_photographer_has_the_name()
    {
        await _rows.AddEventTypeAsync(_photographer, "Wedding");

        await AssertRefusedAsync(
            "UQ_EventType_PhotographerID_Name", () => _rows.AddEventTypeAsync(_photographer, "Wedding"));
        await _rows.AddEventTypeAsync(_other, "Wedding");
    }

    [Fact]
    public async Task Event_type_lasts_two_hours_when_none_are_given()
    {
        await _rows.AddEventTypeAsync(_photographer, "Wedding");

        Assert.Equal([2], await _rows.ReadAsync<int>($"SELECT Hours AS Value FROM dbo.EventType"));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(13)]
    public Task Event_type_is_refused_when_the_hours_are_out_of_range(int hours) =>
        AssertRefusedAsync("CK_EventType_Hours", () => _rows.AddEventTypeAsync(_photographer, "Wedding", hours));

    [Theory]
    [InlineData(1)]
    [InlineData(12)]
    public Task Event_type_is_accepted_when_the_hours_are_at_a_limit(int hours) =>
        _rows.AddEventTypeAsync(_photographer, "Wedding", hours);

    [Fact]
    public async Task Rate_is_refused_when_the_event_type_has_one()
    {
        var eventType = await _rows.AddEventTypeAsync(_photographer, "Wedding");
        await _rows.AddRateAsync(_photographer, eventType, 100m);

        await AssertRefusedAsync("UQ_Rates_EventTypeID", () => _rows.AddRateAsync(_photographer, eventType, 200m));
    }

    [Fact]
    public async Task Rate_is_refused_only_when_the_price_is_negative()
    {
        var eventType = await _rows.AddEventTypeAsync(_photographer, "Wedding");

        await AssertRefusedAsync("CK_Rates_Price", () => _rows.AddRateAsync(_photographer, eventType, -0.01m));
        await _rows.AddRateAsync(_photographer, eventType, 0m);
    }

    [Fact]
    public async Task Rate_is_refused_when_the_event_type_is_another_photographers()
    {
        var eventType = await _rows.AddEventTypeAsync(_other, "Wedding");

        await AssertRefusedAsync("FK_Rates_EventType", () => _rows.AddRateAsync(_photographer, eventType, 100m));
    }

    [Fact]
    public async Task QR_code_is_refused_only_when_the_photographer_does_not_exist()
    {
        await using var db = _database.CreatePlainContext();
        Task<int> AddAsync(int photographer) => db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO dbo.QRCodes (PhotographerID, ImageData, PaymentType, AccountName)
            VALUES ({photographer}, 0x01, N'Example Pay', N'Test Account')
            """);

        await AssertRefusedAsync("FK_QRCodes_Photographers", () => AddAsync(-1));
        await AddAsync(_photographer);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(9)]
    public Task Schedule_is_refused_when_it_does_not_end_after_it_starts(int endHour) =>
        AssertRefusedAsync(
            "CK_Schedules_ScheduleEndTime",
            () => _rows.AddBookingAsync(_photographer, new(2031, 5, 10), new(10, 0), new(endHour, 0)));

    [Fact]
    public async Task Schedule_is_refused_only_when_the_price_is_negative()
    {
        Task<int> AddAsync(decimal? price) =>
            _rows.AddBookingAsync(_photographer, new(2031, 5, 10), new(9, 0), new(10, 0), price: price);

        await AssertRefusedAsync("CK_Schedules_Price", () => AddAsync(-0.01m));
        await AddAsync(0m);
        await AddAsync(null);
    }

    private static async Task AssertRefusedAsync(string rule, Func<Task> add) =>
        Assert.Contains($"\"{rule}\"", (await Assert.ThrowsAsync<SqlException>(add)).Message.Replace('\'', '"'));
}
