using BadCousins.Application.Emails;

namespace BadCousins.Application.Tests.Emails;

public sealed class EmailOptionsTests
{
    [Fact]
    public void Options_are_empty_when_nothing_or_only_blanks_are_set()
    {
        Assert.True(new EmailOptions().IsEmpty);
        Assert.True(new EmailOptions { Host = "", Password = " " }.IsEmpty);
        Assert.False(new EmailOptions().IsComplete);
    }

    [Fact]
    public void Options_are_complete_only_when_every_setting_without_a_default_is_set()
    {
        var options = new EmailOptions { Host = "mail.example.com", UserName = "user", Password = "made-up" };

        Assert.False(options.IsEmpty);
        Assert.False(options.IsComplete);

        options.FromAddress = "studio@example.com";

        Assert.True(options.IsComplete);
    }
}
