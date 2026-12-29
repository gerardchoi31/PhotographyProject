using Microsoft.Data.SqlClient;

namespace BadCousins.Infrastructure.Tests;

/// <summary>These only build connection strings and connect to nothing.</summary>
public sealed class TestServerTests
{
    private readonly TestDatabaseName _name = TestDatabaseName.CreateNew();

    [Theory]
    [InlineData("Server=test.invalid;Database=Photography_Project")]
    [InlineData("Server=test.invalid;Initial Catalog=Gec_Practice")]
    [InlineData("Server=test.invalid;AttachDbFilename=C:\\Data\\Photography_Project.mdf")]
    [InlineData("Server=test.invalid;Database=Photography_Project;Failover Partner=other.invalid")]
    public void Database_is_the_temporary_one_when_the_setting_names_another(string setting)
    {
        var server = new TestServer(setting);

        AssertDatabase(_name.Value, server.GetConnectionString(_name));
        AssertDatabase("master", server.MasterConnectionString);
    }

    [Fact]
    public void Server_and_sign_in_come_from_the_setting()
    {
        var settings = Read("Server=test.invalid,1444;User ID=tester;Password=made-up;TrustServerCertificate=True");

        Assert.Equal("test.invalid,1444", settings.DataSource);
        Assert.Equal("tester", settings.UserID);
        Assert.Equal("made-up", settings.Password);
        Assert.False(settings.IntegratedSecurity);
        Assert.True(settings.TrustServerCertificate);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public void Server_is_the_local_one_with_windows_authentication_when_nothing_is_set(string? setting)
    {
        var settings = Read(setting);

        Assert.Equal("localhost", settings.DataSource);
        Assert.True(settings.IntegratedSecurity);
    }

    private static void AssertDatabase(string expected, string connectionString)
    {
        var settings = new SqlConnectionStringBuilder(connectionString);

        Assert.Equal(expected, settings.InitialCatalog);
        Assert.Empty(settings.AttachDBFilename);
        Assert.Empty(settings.FailoverPartner);
    }

    private SqlConnectionStringBuilder Read(string? setting) => new(new TestServer(setting).GetConnectionString(_name));
}
