using System.Globalization;

namespace BadCousins.Application.Booking;

public static class Price
{
    /// <summary>The price in pesos, such as "₱30,000". Decimals appear only when there are any.</summary>
    public static string Describe(decimal price) =>
        $"₱{price.ToString(price % 1 == 0 ? "N0" : "N2", CultureInfo.InvariantCulture)}";
}
