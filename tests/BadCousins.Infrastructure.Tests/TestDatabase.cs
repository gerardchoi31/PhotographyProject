using System.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BadCousins.Infrastructure.Tests;

/// <summary>
/// A temporary database with the tables from create_tables.sql, used through the real repositories.
/// Disposing drops it. Only an instance whose own CREATE DATABASE succeeded exists, so it can drop nothing else.
/// </summary>
internal sealed class TestDatabase : IAsyncDisposable
{
    private static readonly TimeSpan _longestWait = TimeSpan.FromSeconds(10);

    private readonly TestServer _server;
    private readonly ServiceProvider _services;
    private readonly Type _siteContextType;

    private TestDatabase(TestServer server, TestDatabaseName name)
    {
        _server = server;
        Name = name;
        var services = new ServiceCollection().AddInfrastructure(ConnectionString);
        _siteContextType = services.Select(service => service.ServiceType).Single(type => type.IsSubclassOf(typeof(DbContext)));
        _services = services.BuildServiceProvider();
    }

    public TestDatabaseName Name { get; }

    public string ConnectionString => _server.GetConnectionString(Name);

    public static async Task<TestDatabase> CreateAsync(
        TestServer server, TestDatabaseName name, IReadOnlyList<string> schema)
    {
        await CreateEmptyAsync(server, name);
        var database = new TestDatabase(server, name);

        try
        {
            await RunSchemaAsync(database.ConnectionString, name, schema);
            return database;
        }
        catch
        {
            await database.DisposeAsync();
            throw;
        }
    }

    /// <summary>Runs nothing when the connection is to any database other than the expected one.</summary>
    public static async Task RunSchemaAsync(
        string connectionString, TestDatabaseName expected, IReadOnlyList<string> schema)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        foreach (var batch in schema)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT DB_NAME()";
            var actual = (string?)await command.ExecuteScalarAsync();

            if (actual != expected.Value)
            {
                throw new InvalidOperationException(
                    $"The schema script was not run: the connection is to '{actual}', not '{expected.Value}'.");
            }

            command.CommandText = batch;
            await command.ExecuteNonQueryAsync();
        }
    }

    /// <summary>Like a request to the site, each scope has its own database context.</summary>
    public AsyncServiceScope CreateScope() => _services.CreateAsyncScope();

    /// <summary>The context the repositories use. Its type is internal, so it is found among the registered services.</summary>
    public DbContext GetSiteContext(AsyncServiceScope scope) =>
        (DbContext)scope.ServiceProvider.GetRequiredService(_siteContextType);

    /// <summary>For writing and checking rows with plain SQL. It has no mapping, so it cannot repeat a mistake in the site's.</summary>
    public DbContext CreatePlainContext() =>
        new(new DbContextOptionsBuilder().UseSqlServer(ConnectionString).Options);

    /// <summary>Each test starts with this, so it sees no rows from another one, even one that failed.</summary>
    public async Task EmptyAsync()
    {
        await using var db = CreatePlainContext();
        await db.Database.ExecuteSqlAsync(
            $"""
            IF DB_NAME() <> {Name.Value} THROW 50000, N'This is not the temporary test database.', 1;
            DELETE FROM dbo.Rates;
            DELETE FROM dbo.EventType;
            DELETE FROM dbo.Questions;
            DELETE FROM dbo.Portfolio;
            DELETE FROM dbo.QRCodes;
            DELETE FROM dbo.Pictures;
            DELETE FROM dbo.Schedules;
            DELETE FROM dbo.Customers;
            DELETE FROM dbo.Photographers;
            """);
    }

    /// <summary>
    /// Runs the calls at the same moment every time, not by luck: customers and schedules can be read but not
    /// changed until every call is waiting to write, so each has already done its checks.
    /// </summary>
    public async Task<bool[]> RunTogetherAsync(params Func<Task<bool>>[] calls)
    {
        await using var db = CreatePlainContext();
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlAsync(
            $"""
            DECLARE @rows INT;
            SELECT @rows = COUNT(*) FROM dbo.Customers WITH (TABLOCK, HOLDLOCK);
            SELECT @rows = COUNT(*) FROM dbo.Schedules WITH (TABLOCK, HOLDLOCK);
            """);

        var running = calls.Select(call => call()).ToList();
        await WaitUntilBlockedAsync(calls.Length);
        await transaction.RollbackAsync();

        return await Task.WhenAll(running);
    }

    public async ValueTask DisposeAsync()
    {
        await _services.DisposeAsync();
        SqlConnection.ClearAllPools();

        await using var connection = new SqlConnection(_server.MasterConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            DECLARE @quoted NVARCHAR(258) = QUOTENAME(@name);
            EXEC (N'ALTER DATABASE ' + @quoted + N' SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE ' + @quoted);
            """;
        command.Parameters.AddWithValue("@name", Name.Value);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task CreateEmptyAsync(TestServer server, TestDatabaseName name)
    {
        try
        {
            await using var connection = new SqlConnection(server.MasterConnectionString);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();

            // SQL Server takes no parameter for the name here, so it is quoted on the server.
            command.CommandText =
                """
                DECLARE @quoted NVARCHAR(258) = QUOTENAME(@name);
                EXEC (N'CREATE DATABASE ' + @quoted);
                """;
            command.Parameters.AddWithValue("@name", name.Value);
            await command.ExecuteNonQueryAsync();
        }
        catch (SqlException exception)
        {
            throw new InvalidOperationException(
                "The database tests need a SQL Server where they can create a temporary database. Start the local "
                + $"default instance, or set the environment variable {TestServer.VariableName} to the connection "
                + $"string of another server. The reason: {exception.Message}",
                exception);
        }
    }

    private async Task WaitUntilBlockedAsync(int calls)
    {
        await using var db = CreatePlainContext();
        var waited = Stopwatch.StartNew();

        while (true)
        {
            var blocked = await db.Database.SqlQuery<int>(
                $"""
                SELECT COUNT(DISTINCT request_session_id) AS Value
                FROM sys.dm_tran_locks
                WHERE resource_database_id = DB_ID() AND request_status <> 'GRANT'
                """).ToListAsync();

            if (blocked[0] == calls)
            {
                return;
            }

            if (waited.Elapsed > _longestWait)
            {
                throw new TimeoutException($"{blocked[0]} of {calls} calls were waiting to write.");
            }

            await Task.Delay(10);
        }
    }
}
