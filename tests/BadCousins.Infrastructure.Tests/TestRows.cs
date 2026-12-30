using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BadCousins.Infrastructure.Tests;

/// <summary>Adds made-up rows and reads what is stored, with plain SQL. Methods that add return the new ID.</summary>
internal sealed class TestRows(TestDatabase database)
{
    public Task<int> AddPhotographerAsync(
        string firstName = "Test",
        string lastName = "Photographer",
        string? email = null,
        string? phone = null,
        string? facebook = null,
        string? location = null,
        string? passwordHash = null,
        bool mustChangePassword = false) =>
        ReadOneAsync<int>(
            $"""
            INSERT INTO dbo.Photographers
                (FirstName, LastName, Email, Phone, FacebookAccount, Location, PasswordHash, MustChangePassword)
            OUTPUT INSERTED.PhotographerID AS Value
            VALUES ({firstName}, {lastName}, {email ?? $"{Guid.NewGuid():N}@example.com"}, {phone}, {facebook},
                {location}, {passwordHash}, {mustChangePassword})
            """);

    public Task<int> AddBookingAsync(
        int photographerId,
        DateOnly date,
        TimeOnly from,
        TimeOnly to,
        DateTime? cancelledAt = null,
        DateTime? approvedAt = null,
        string firstName = "Test",
        string lastName = "Customer",
        string? email = null,
        string? phone = null,
        string? eventType = null,
        decimal? price = null) =>
        ReadOneAsync<int>(
            $"""
            INSERT INTO dbo.Customers (PhotographerID, FirstName, LastName, Email, Phone, EventType)
            VALUES ({photographerId}, {firstName}, {lastName}, {email}, {phone}, {eventType});
            INSERT INTO dbo.Schedules
                (CustomerID, PhotographerID, ScheduleDate, ScheduleTime, ScheduleEndTime, CancelledAt, ApprovedAt, Price)
            OUTPUT INSERTED.ScheduleID AS Value
            VALUES (SCOPE_IDENTITY(), {photographerId}, {date}, {from}, {to}, {cancelledAt}, {approvedAt}, {price});
            """);

    public Task<int> AddEventTypeAsync(int photographerId, string name) =>
        ReadOneAsync<int>(
            $"""
            INSERT INTO dbo.EventType (PhotographerID, Name)
            OUTPUT INSERTED.EventTypeID AS Value
            VALUES ({photographerId}, {name})
            """);

    public Task<int> AddEventTypeAsync(int photographerId, string name, int hours) =>
        ReadOneAsync<int>(
            $"""
            INSERT INTO dbo.EventType (PhotographerID, Name, Hours)
            OUTPUT INSERTED.EventTypeID AS Value
            VALUES ({photographerId}, {name}, {hours})
            """);

    public Task<int> AddRateAsync(int photographerId, int eventTypeId, decimal price) =>
        ReadOneAsync<int>(
            $"""
            INSERT INTO dbo.Rates (PhotographerID, EventTypeID, Price)
            OUTPUT INSERTED.RateID AS Value
            VALUES ({photographerId}, {eventTypeId}, {price})
            """);

    public Task<int> AddPictureAsync(int photographerId, byte[]? imageData, string? title = null)
    {
        // SQL Server refuses a missing image unless the parameter says it is binary.
        var image = new SqlParameter("@image", SqlDbType.VarBinary, -1) { Value = (object?)imageData ?? DBNull.Value };

        return ReadOneAsync<int>(
            $"""
            INSERT INTO dbo.Pictures (PhotographerID, Title, ImageData)
            OUTPUT INSERTED.PictureID AS Value
            VALUES ({photographerId}, {title}, {image})
            """);
    }

    public Task<int> AddQRCodeAsync(int photographerId, string paymentType, string accountName, byte[] imageData) =>
        ReadOneAsync<int>(
            $"""
            INSERT INTO dbo.QRCodes (PhotographerID, PaymentType, AccountName, ImageData)
            OUTPUT INSERTED.QRCodeID AS Value
            VALUES ({photographerId}, {paymentType}, {accountName}, {imageData})
            """);

    public async Task<SavedBooking> GetBookingAsync(int bookingId) =>
        (await ReadAsync<SavedBooking>(
            $"""
            SELECT s.PhotographerID AS PhotographerId, c.PhotographerID AS CustomerPhotographerId,
                s.ScheduleDate AS Date, s.ScheduleTime AS [From], s.ScheduleEndTime AS [To],
                c.FirstName, c.LastName, c.Email, c.Phone, c.EventType, s.CancelledAt, s.ApprovedAt, s.Price
            FROM dbo.Schedules s
            JOIN dbo.Customers c ON c.CustomerID = s.CustomerID
            WHERE s.ScheduleID = {bookingId}
            """)).Single();

    public Task<IReadOnlyList<int>> ListBookingIdsAsync() =>
        ReadAsync<int>($"SELECT ScheduleID AS Value FROM dbo.Schedules ORDER BY ScheduleID");

    public Task<int> CountCustomersAsync() => ReadOneAsync<int>($"SELECT COUNT(*) AS Value FROM dbo.Customers");

    public async Task<IReadOnlyList<T>> ReadAsync<T>(FormattableString sql)
    {
        await using var db = database.CreatePlainContext();
        return await db.Database.SqlQuery<T>(sql).ToListAsync();
    }

    private async Task<T> ReadOneAsync<T>(FormattableString sql) => (await ReadAsync<T>(sql)).Single();
}
