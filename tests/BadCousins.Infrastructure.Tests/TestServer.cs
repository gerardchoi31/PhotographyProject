using Microsoft.Data.SqlClient;

namespace BadCousins.Infrastructure.Tests;

/// <summary>
/// The SQL Server the tests use. Only its address, sign-in and encryption are taken from the connection string,
/// so a database named there is never opened. The site's settings and user secrets are never read.
/// </summary>
internal sealed class TestServer(string? connectionString)
{
    public const string VariableName = "BADCOUSINS_TEST_SERVER";

    private const string Local = "Server=localhost;Integrated Security=True;TrustServerCertificate=True";

    private readonly SqlConnectionStringBuilder _settings =
        new(string.IsNullOrWhiteSpace(connectionString) ? Local : connectionString);

    /// <summary>For creating and dropping databases, which cannot be done from inside them.</summary>
    public string MasterConnectionString => Build("master");

    public static TestServer FromEnvironment() => new(Environment.GetEnvironmentVariable(VariableName));

    public string GetConnectionString(TestDatabaseName database) => Build(database.Value);

    private string Build(string database) =>
        new SqlConnectionStringBuilder
        {
            DataSource = _settings.DataSource,
            IntegratedSecurity = _settings.IntegratedSecurity,
            UserID = _settings.UserID,
            Password = _settings.Password,
            Encrypt = _settings.Encrypt,
            TrustServerCertificate = _settings.TrustServerCertificate,
            InitialCatalog = database,
            ApplicationName = "Bad Cousins database tests"
        }.ConnectionString;
}
