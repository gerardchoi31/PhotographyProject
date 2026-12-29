namespace BadCousins.Infrastructure.Tests;

/// <summary>Creates one database for the run and drops it at the end, also when tests fail.</summary>
public sealed class DatabaseFixture : IAsyncLifetime
{
    private TestDatabase? _database;

    internal TestDatabase Database =>
        _database ?? throw new InvalidOperationException("The test database has not been created.");

    public async Task InitializeAsync() =>
        _database = await TestDatabase.CreateAsync(
            TestServer.FromEnvironment(), TestDatabaseName.CreateNew(), SchemaScript.Load());

    public async Task DisposeAsync()
    {
        if (_database is not null)
        {
            await _database.DisposeAsync();
        }
    }
}
