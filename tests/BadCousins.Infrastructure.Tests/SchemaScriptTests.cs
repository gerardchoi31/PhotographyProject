namespace BadCousins.Infrastructure.Tests;

/// <summary>These only read text and connect to nothing.</summary>
public sealed class SchemaScriptTests
{
    private const string Start = "USE Photography_Project;\r\nGO\r\n";

    [Fact]
    public void Load_leaves_out_the_switch_to_the_real_database()
    {
        var batch = Assert.Single(SchemaScript.Load());

        Assert.Contains("CREATE TABLE dbo.Photographers", batch);
        Assert.DoesNotContain("Photography_Project", batch);
    }

    [Fact]
    public void Prepare_splits_the_script_where_a_line_says_go() =>
        Assert.Equal(
            ["SELECT 'GO';", "SELECT 2;"],
            SchemaScript.Prepare($"{Start}SELECT 'GO';\r\nGO\r\nSELECT 2;\ngo").Select(batch => batch.Trim()));

    [Theory]
    [InlineData("USE Photography_Project;")]
    [InlineData("use [Photography_Project]")]
    [InlineData("SELECT 1; USE master;")]
    [InlineData("USE/**/tempdb")]
    [InlineData("DELETE FROM Photography_Project.dbo.Customers;")]
    [InlineData("DROP DATABASE [PHOTOGRAPHY_PROJECT];")]
    [InlineData("SELECT * FROM Gec_Practice.dbo.Example;")]
    public void Prepare_refuses_the_script_when_it_could_still_reach_a_real_database(string batch)
    {
        Assert.Throws<InvalidOperationException>(() => SchemaScript.Prepare($"{Start}{batch}\r\nGO"));
        Assert.Throws<InvalidOperationException>(() => SchemaScript.Prepare($"SELECT 1;\r\nGO\r\n{batch}"));
    }

    [Theory]
    [InlineData("")]
    [InlineData(Start)]
    public void Prepare_refuses_the_script_when_nothing_is_left_to_run(string script) =>
        Assert.Throws<InvalidOperationException>(() => SchemaScript.Prepare(script));
}
