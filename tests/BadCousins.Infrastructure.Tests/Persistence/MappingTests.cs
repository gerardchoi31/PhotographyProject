using BadCousins.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;

namespace BadCousins.Infrastructure.Tests.Persistence;

/// <summary>Compares the site's own mapping with the tables that create_tables.sql makes.</summary>
[Collection(DatabaseCollection.Name)]
public sealed class MappingTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly string[] _unmappedColumns =
        ["Pictures.FilePath", "Pictures.UploadedAt", "QRCodes.Title", "Schedules.Location", "Schedules.Notes"];

    private readonly TestDatabase _database = fixture.Database;
    private readonly TestRows _rows = new(fixture.Database);
    private readonly AsyncServiceScope _scope = fixture.Database.CreateScope();

    private DbContext Site => _database.GetSiteContext(_scope);

    public Task InitializeAsync() => _database.EmptyAsync();

    public async Task DisposeAsync() => await _scope.DisposeAsync();

    [Fact]
    public async Task Columns_have_the_same_names_types_and_nullability_as_the_tables()
    {
        var mapped = Site.Model.GetEntityTypes().SelectMany(Describe).Order(StringComparer.Ordinal).ToList();
        var tables = Site.Model.GetEntityTypes().Select(entity => $"{entity.GetTableName()}.").ToList();

        var stored = await _rows.ReadAsync<string>(
            $"""
            SELECT CONCAT(t.name, '.', c.name, ' ', y.name,
                CASE
                    WHEN y.name IN ('nvarchar', 'varbinary') AND c.max_length = -1 THEN '(max)'
                    WHEN y.name = 'nvarchar' THEN CONCAT('(', c.max_length / 2, ')')
                    WHEN y.name = 'decimal' THEN CONCAT('(', c.precision, ',', c.scale, ')')
                    WHEN y.name IN ('time', 'datetime2') THEN CONCAT('(', c.scale, ')')
                END,
                IIF(c.is_nullable = 1, ' null', ' not null'),
                IIF(EXISTS (
                    SELECT 1
                    FROM sys.indexes i
                    JOIN sys.index_columns k ON k.object_id = i.object_id AND k.index_id = i.index_id
                    WHERE i.is_primary_key = 1 AND i.object_id = t.object_id AND k.column_id = c.column_id), ' key', '')) AS Value
            FROM sys.tables t
            JOIN sys.columns c ON c.object_id = t.object_id
            JOIN sys.types y ON y.user_type_id = c.user_type_id
            """);

        Assert.Equal(
            stored
                .Where(column => tables.Any(table => column.StartsWith(table, StringComparison.Ordinal)))
                .Where(column => !_unmappedColumns.Contains(column.Split(' ')[0]))
                .Order(StringComparer.Ordinal),
            mapped);
    }

    [Fact]
    public async Task Every_mapped_entity_can_be_read()
    {
        var photographerId = await _rows.AddPhotographerAsync(
            "First", "Last", "first@example.com", "555-0100", "facebook text", "Example City", "made-up hash", true);
        var bookingId = await _rows.AddBookingAsync(
            photographerId, new(2031, 5, 10), new(9, 0), new(11, 0), new(2031, 4, 2, 9, 45, 30),
            new(2031, 4, 1, 8, 30, 15), "Example", "Visitor", "visitor@example.com", "555-0101", "Baptism", 2345.75m);
        var eventTypeId = await _rows.AddEventTypeAsync(photographerId, "Wedding", 5);
        var rateId = await _rows.AddRateAsync(photographerId, eventTypeId, 1234.50m);
        var pictureId = await _rows.AddPictureAsync(photographerId, [1, 2, 3], "Example title");
        var codeId = await _rows.AddQRCodeAsync(photographerId, "Example Pay", "Test Account", [4, 5, 6]);

        // A new entity must be added to this test.
        Assert.Equal(
            [
                nameof(Customer), nameof(EventType), nameof(Photographer), nameof(Picture), nameof(QRCode), nameof(Rate),
                nameof(Schedule)
            ],
            Site.Model.GetEntityTypes().Select(entity => entity.ClrType.Name).Order(StringComparer.Ordinal));

        Assert.Equivalent(
            new Photographer
            {
                Id = photographerId, FirstName = "First", LastName = "Last", Email = "first@example.com",
                Phone = "555-0100", FacebookAccount = "facebook text", Location = "Example City",
                PasswordHash = "made-up hash", MustChangePassword = true
            },
            await ReadOnlyRowAsync<Photographer>(),
            strict: true);

        var schedule = await ReadOnlyRowAsync<Schedule>();
        Assert.Equivalent(
            new Customer
            {
                Id = schedule.CustomerId, PhotographerId = photographerId, FirstName = "Example", LastName = "Visitor",
                Email = "visitor@example.com", Phone = "555-0101", EventType = "Baptism"
            },
            await ReadOnlyRowAsync<Customer>(),
            strict: true);
        Assert.Equivalent(
            new Schedule
            {
                Id = bookingId, CustomerId = schedule.CustomerId, PhotographerId = photographerId,
                Date = new(2031, 5, 10), StartTime = new(9, 0), EndTime = new(11, 0),
                CancelledAt = new(2031, 4, 2, 9, 45, 30), ApprovedAt = new(2031, 4, 1, 8, 30, 15), Price = 2345.75m
            },
            schedule,
            strict: true);

        Assert.Equivalent(
            new EventType { Id = eventTypeId, PhotographerId = photographerId, Name = "Wedding", Hours = 5 },
            await ReadOnlyRowAsync<EventType>(),
            strict: true);
        Assert.Equivalent(
            new Rate { Id = rateId, PhotographerId = photographerId, EventTypeId = eventTypeId, Price = 1234.50m },
            await ReadOnlyRowAsync<Rate>(),
            strict: true);
        Assert.Equivalent(
            new Picture { Id = pictureId, PhotographerId = photographerId, Title = "Example title", ImageData = [1, 2, 3] },
            await ReadOnlyRowAsync<Picture>(),
            strict: true);
        Assert.Equivalent(
            new QRCode
            {
                Id = codeId, PhotographerId = photographerId, PaymentType = "Example Pay", AccountName = "Test Account",
                ImageData = [4, 5, 6]
            },
            await ReadOnlyRowAsync<QRCode>(),
            strict: true);
    }

    private static IEnumerable<string> Describe(IEntityType entity) =>
        entity.GetProperties().Select(property =>
            $"{entity.GetTableName()}.{property.GetColumnName()} {property.GetColumnType()}"
            + (property.IsNullable ? " null" : " not null")
            + (property.IsPrimaryKey() ? " key" : ""));

    private Task<T> ReadOnlyRowAsync<T>()
        where T : class =>
        Site.Set<T>().AsNoTracking().SingleAsync();
}
