namespace BadCousins.Web.Tests.Fakes;

/// <summary>The fourth photographer has none.</summary>
internal sealed record FakeEventType(int Id, FakePhotographer Photographer, string Name, decimal? Price, int Hours)
{
    public static FakeEventType Wedding { get; } = new(21, FakePhotographer.Second, "Wedding", 30000m, 2);

    public static FakeEventType Baptism { get; } = new(22, FakePhotographer.Second, "Baptism", 1234.50m, 3);

    public static FakeEventType ThirdsWedding { get; } = new(23, FakePhotographer.Third, "Wedding", 28000m, 1);

    public static FakeEventType WithoutPrice { get; } = new(24, FakePhotographer.Second, "Other", null, 12);

    public static IReadOnlyList<FakeEventType> All { get; } = [Wedding, Baptism, ThirdsWedding, WithoutPrice];
}
