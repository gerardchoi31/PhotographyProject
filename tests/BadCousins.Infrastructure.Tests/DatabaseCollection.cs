namespace BadCousins.Infrastructure.Tests;

/// <summary>Test classes in this collection share one database and run one after another, never at the same time.</summary>
[CollectionDefinition(Name)]
public sealed class DatabaseCollection : ICollectionFixture<DatabaseFixture>
{
    public const string Name = "Database";
}
