using BadCousins.Web.Links;
using Microsoft.AspNetCore.DataProtection;

namespace BadCousins.Web.Tests.Links;

public sealed class LinkTokensTests
{
    private const int Id = 42;

    private readonly EphemeralDataProtectionProvider _keys = new();
    private readonly LinkTokens _links;

    public LinkTokensTests() => _links = new LinkTokens(_keys);

    public static TheoryData<LinkKind> Kinds => new(Enum.GetValues<LinkKind>());

    public static TheoryData<LinkKind, LinkKind> DifferentKinds
    {
        get
        {
            var pairs = new TheoryData<LinkKind, LinkKind>();
            foreach (var kind in Enum.GetValues<LinkKind>())
            {
                foreach (var other in Enum.GetValues<LinkKind>().Where(other => other != kind))
                {
                    pairs.Add(kind, other);
                }
            }

            return pairs;
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void Read_returns_the_id_when_the_token_is_of_that_kind(LinkKind kind) =>
        Assert.Equal(Id, _links.Read(kind, _links.Create(kind, Id)));

    [Theory]
    [MemberData(nameof(Kinds))]
    public void Create_returns_the_same_token_when_repeated(LinkKind kind)
    {
        var token = _links.Create(kind, Id);

        Assert.Equal(token, _links.Create(kind, Id));
        Assert.NotEqual(token, _links.Create(kind, Id + 1));
    }

    [Theory]
    [MemberData(nameof(DifferentKinds))]
    public void Read_returns_null_when_the_token_is_of_another_kind(LinkKind kind, LinkKind other) =>
        Assert.Null(_links.Read(kind, _links.Create(other, Id)));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("42")]
    [InlineData("not a token")]
    public void Read_returns_null_when_the_value_is_missing_or_is_not_a_token(string? value) =>
        Assert.Null(_links.Read(LinkKind.Picture, value));

    [Fact]
    public void Read_returns_null_when_the_token_is_altered_or_cut_short()
    {
        var token = _links.Create(LinkKind.Picture, Id);

        Assert.Null(_links.Read(LinkKind.Picture, BadTokenExtensions.Alter(token)));
        Assert.Null(_links.Read(LinkKind.Picture, token[..^4]));
    }

    [Fact]
    public void Read_accepts_a_token_from_before_a_restart_only_when_the_keys_are_the_same()
    {
        var token = _links.Create(LinkKind.Picture, Id);

        Assert.Equal(Id, new LinkTokens(_keys).Read(LinkKind.Picture, token));
        Assert.Null(new LinkTokens(new EphemeralDataProtectionProvider()).Read(LinkKind.Picture, token));
    }
}
