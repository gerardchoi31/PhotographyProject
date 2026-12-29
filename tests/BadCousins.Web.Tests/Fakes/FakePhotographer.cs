namespace BadCousins.Web.Tests.Fakes;

internal sealed record FakePhotographer(int Id, string Name, string Email, bool MustChangePassword)
{
    /// <summary>Every fake photographer signs in with this one.</summary>
    public const string Password = "made up test words";

    /// <summary>The photographer in Gallery:ExcludedPhotographerId.</summary>
    public static FakePhotographer Excluded { get; } = new(1, "First Tester", "first@example.com", false);

    public static FakePhotographer Second { get; } = new(2, "Second Tester", "second@example.com", false);

    public static FakePhotographer Third { get; } = new(3, "Third Tester", "third@example.com", false);

    public static FakePhotographer WithTemporaryPassword { get; } =
        new(4, "Fourth Tester", "fourth@example.com", true);

    public static IReadOnlyList<FakePhotographer> All { get; } = [Excluded, Second, Third, WithTemporaryPassword];
}
