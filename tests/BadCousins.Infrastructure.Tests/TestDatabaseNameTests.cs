namespace BadCousins.Infrastructure.Tests;

public sealed class TestDatabaseNameTests
{
    [Fact]
    public void CreateNew_gives_a_different_name_with_the_prefix_each_time()
    {
        var name = TestDatabaseName.CreateNew();

        Assert.StartsWith("BadCousinsTests_", name.Value);
        Assert.NotEqual(name, TestDatabaseName.CreateNew());
    }

    // Creating and dropping accept only this type, so what it refuses they never see.
    [Theory]
    [InlineData("")]
    [InlineData("Photography_Project")]
    [InlineData("Gec_Practice")]
    [InlineData("master")]
    [InlineData("BadCousinsTests")]
    [InlineData("BadCousinsTests_")]
    [InlineData("BadCousinsTests_Photography_Project")]
    [InlineData("badcousinstests_0123456789abcdef0123456789abcdef")]
    [InlineData("xBadCousinsTests_0123456789abcdef0123456789abcdef")]
    [InlineData("BadCousinsTests_0123456789abcdef0123456789abcdef\n")]
    [InlineData("BadCousinsTests_0123456789abcdef0123456789abcdef]; DROP DATABASE [Photography_Project")]
    public void Name_is_refused_when_it_is_not_a_temporary_databases(string name) =>
        Assert.Throws<ArgumentException>(() => new TestDatabaseName(name));
}
