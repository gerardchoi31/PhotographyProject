namespace BadCousins.Web.Tests.Fakes;

/// <summary>Always the same moment in the same time zone, whatever the computer's own are.</summary>
internal sealed class FakeTimeProvider : TimeProvider
{
    public static DateTime Now { get; } = new(2026, 6, 15, 14, 0, 0);

    public static DateOnly Today => DateOnly.FromDateTime(Now);

    public override TimeZoneInfo LocalTimeZone { get; } =
        TimeZoneInfo.CreateCustomTimeZone("Test", TimeSpan.FromHours(8), "Test", "Test");

    public override DateTimeOffset GetUtcNow() => new(Now.AddHours(-8), TimeSpan.Zero);
}
