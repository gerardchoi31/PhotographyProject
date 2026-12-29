using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BadCousins.Infrastructure.Tests;

/// <summary>Checks that the tests can change only the database they created. Real names are never sent to a server.</summary>
[Collection(DatabaseCollection.Name)]
public sealed class TestDatabaseTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly TestServer _server = TestServer.FromEnvironment();

    private readonly TestDatabase _database = fixture.Database;
    private readonly TestRows _rows = new(fixture.Database);

    public Task InitializeAsync() => _database.EmptyAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Queries_run_in_the_temporary_database() =>
        Assert.Equal([_database.Name.Value], await _rows.ReadAsync<string>($"SELECT DB_NAME() AS Value"));

    [Fact]
    public async Task Schema_is_not_run_when_the_connection_is_to_another_database()
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => TestDatabase.RunSchemaAsync(
            _database.ConnectionString, TestDatabaseName.CreateNew(), ["CREATE TABLE dbo.Unexpected (ID INT);"]));

        Assert.Contains("was not run", error.Message);
        Assert.DoesNotContain("Unexpected", await ListTablesAsync());
    }

    [Fact]
    public async Task Dispose_drops_only_the_database_it_created()
    {
        var name = TestDatabaseName.CreateNew();

        await using (await TestDatabase.CreateAsync(_server, name, ["CREATE TABLE dbo.Example (ID INT);"]))
        {
            Assert.True(await ExistsAsync(name));
        }

        Assert.False(await ExistsAsync(name));
        Assert.True(await ExistsAsync(_database.Name));
    }

    [Fact]
    public async Task Create_leaves_no_database_when_the_schema_fails()
    {
        var name = TestDatabaseName.CreateNew();

        await Assert.ThrowsAsync<SqlException>(
            () => TestDatabase.CreateAsync(_server, name, ["CREATE TABLE dbo.Example (Wrong);"]));

        Assert.False(await ExistsAsync(name));
    }

    [Fact]
    public async Task Create_keeps_the_database_when_it_already_exists()
    {
        await _rows.AddPhotographerAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => TestDatabase.CreateAsync(_server, _database.Name, ["DELETE FROM dbo.Photographers;"]));

        Assert.Equal([1], await _rows.ReadAsync<int>($"SELECT COUNT(*) AS Value FROM dbo.Photographers"));
    }

    [Fact]
    public async Task Create_says_what_is_needed_when_the_server_cannot_be_reached()
    {
        var unreachable = new TestServer("Server=tcp:127.0.0.1,1;User ID=tester;Password=made-up");

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => TestDatabase.CreateAsync(unreachable, TestDatabaseName.CreateNew(), []));

        Assert.Contains("need a SQL Server", error.Message);
        Assert.Contains(TestServer.VariableName, error.Message);
        Assert.DoesNotContain("made-up", error.ToString());
    }

    [Fact]
    public async Task Empty_removes_the_rows_of_every_table()
    {
        // A new table must be added to EmptyAsync and here.
        Assert.Equal(
            [
                "Customers", "EventType", "Photographers", "Pictures", "Portfolio", "QRCodes", "Questions", "Rates",
                "Schedules"
            ],
            await ListTablesAsync());
        var photographer = await _rows.AddPhotographerAsync();
        await _rows.AddBookingAsync(photographer, new(2031, 5, 10), new(9, 0), new(10, 0));
        await _rows.AddRateAsync(photographer, await _rows.AddEventTypeAsync(photographer, "Wedding"), 100m);
        await _rows.AddPictureAsync(photographer, [1]);
        await using (var db = _database.CreatePlainContext())
        {
            await db.Database.ExecuteSqlAsync(
                $"""
                INSERT INTO dbo.Portfolio (PhotographerID, Title) VALUES ({photographer}, N'Example');
                INSERT INTO dbo.QRCodes (PhotographerID, ImageData, PaymentType, AccountName)
                VALUES ({photographer}, 0x01, N'Example Pay', N'Test Account');
                INSERT INTO dbo.Questions (QuestionText) VALUES (N'Example?');
                """);
        }

        Assert.Equal(9, (await ListTablesWithRowsAsync()).Count);

        await _database.EmptyAsync();

        Assert.Empty(await ListTablesWithRowsAsync());
    }

    private async Task<bool> ExistsAsync(TestDatabaseName name) =>
        (await _rows.ReadAsync<int>($"SELECT COUNT(*) AS Value FROM sys.databases WHERE name = {name.Value}"))[0] == 1;

    private Task<IReadOnlyList<string>> ListTablesAsync() =>
        _rows.ReadAsync<string>($"SELECT name AS Value FROM sys.tables ORDER BY name");

    private Task<IReadOnlyList<string>> ListTablesWithRowsAsync() =>
        _rows.ReadAsync<string>(
            $"""
            SELECT t.name AS Value
            FROM sys.tables t
            JOIN sys.partitions p ON p.object_id = t.object_id AND p.index_id IN (0, 1)
            WHERE p.rows > 0
            """);
}
