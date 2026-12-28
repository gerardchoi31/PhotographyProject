using BadCousins.Application.Emails;

namespace BadCousins.Application.Tests.Emails;

public sealed class EmailAddressTests
{
    [Theory]
    [InlineData("visitor@example.com")]
    [InlineData("first.last+photos@mail.example.com")]
    public void IsValid_accepts_one_plain_address(string value) => Assert.True(EmailAddress.IsValid(value));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("visitor")]
    [InlineData("visitor@")]
    [InlineData(" visitor@example.com")]
    [InlineData("Visitor <visitor@example.com>")]
    [InlineData("visitor@example.com, other@example.com")]
    [InlineData("visitor@example.com;other@example.com")]
    [InlineData("visitor@example.com\r\nBcc: other@example.com")]
    [InlineData("visitor@example.com\n")]
    public void IsValid_refuses_anything_else(string? value) => Assert.False(EmailAddress.IsValid(value));
}
