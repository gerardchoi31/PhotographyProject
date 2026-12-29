namespace BadCousins.Application.Booking;

public static class EventTypeText
{
    /// <summary>The name and the price in pesos, such as "Wedding (₱30,000)", or only the name when there is no price.</summary>
    public static string Describe(string name, decimal? price) =>
        price is { } amount ? $"{name} ({Price.Describe(amount)})" : name;
}
