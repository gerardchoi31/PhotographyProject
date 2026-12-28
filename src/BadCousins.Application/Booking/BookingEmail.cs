using System.Globalization;
using BadCousins.Application.Emails;

namespace BadCousins.Application.Booking;

/// <summary>Writes the emails that tell a customer what their photographer did with a booking.</summary>
internal static class BookingEmail
{
    public static EmailMessage CreateApproval(
        string to, PhotographerBooking booking, PhotographerContact photographer) =>
        Create(
            to,
            booking,
            photographer,
            "approved",
            "Good news! Your booking is approved.",
            "If you have any questions, reply to this email or contact your photographer:");

    public static EmailMessage CreateCancellation(
        string to, PhotographerBooking booking, PhotographerContact photographer) =>
        Create(
            to,
            booking,
            photographer,
            "cancelled",
            "We’re sorry, but your booking is cancelled.",
            "If you have any questions or would like to book again, reply to this email or contact your photographer:");

    private static EmailMessage Create(
        string to,
        PhotographerBooking booking,
        PhotographerContact photographer,
        string outcome,
        string opening,
        string invitation)
    {
        // Emails are in English whatever the server's culture is.
        var english = CultureInfo.InvariantCulture;
        var date = booking.Date.ToString("dddd d MMMM yyyy", english);
        var photographerName = ToOneLine(photographer.Name);

        List<string> lines =
        [
            $"Hello {ToOneLine(booking.CustomerName)},",
            "",
            opening,
            "",
            $"Date: {date}",
            string.Create(english, $"Time: {booking.From:h:mm tt} to {booking.To:h:mm tt}"),
            $"Photographer: {photographerName}",
            "",
            invitation,
            "",
            photographerName,
            $"Email: {photographer.Email}"
        ];

        if (!string.IsNullOrWhiteSpace(photographer.Phone))
        {
            lines.Add($"Phone: {photographer.Phone}");
        }

        lines.AddRange(["", "Thank you,", "Bad Cousins Photography"]);

        return new EmailMessage(
            to, photographer.Email, $"Your booking on {date} is {outcome}", string.Join("\r\n", lines));
    }

    // Customers type their own names, so a line break in one could add lines that look like ours.
    private static string ToOneLine(string value) =>
        string.Concat(value.Select(c => char.IsControl(c) || c is '\u2028' or '\u2029' ? ' ' : c));
}
