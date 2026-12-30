using System.Globalization;
using BadCousins.Application.Emails;
using BadCousins.Application.Gallery;

namespace BadCousins.Application.Booking;

/// <summary>
/// Writes the emails about a booking: to both when it is made, and to the customer when it is approved or cancelled.
/// </summary>
internal static class BookingEmail
{
    // Emails are in English whatever the server’s culture is.
    private static readonly CultureInfo _english = CultureInfo.InvariantCulture;

    private static readonly string[] _closing = ["Thank you,", "Bad Cousins Photography"];

    /// <summary>Tells the photographer about a new booking. A reply goes to the customer.</summary>
    public static EmailMessage CreateNotice(NewBooking booking, PhotographerContact photographer)
    {
        var date = DescribeDate(booking.Date);

        List<string> lines =
        [
            $"Hello {ToOneLine(photographer.Name)},",
            "",
            "You have a new booking. Its time is now taken on the site.",
            "",
            $"Date: {date}",
            $"Time: {DescribeTimes(booking.From, booking.To)}"
        ];

        AddEventType(lines, booking);
        lines.AddRange(
            ["", $"Customer: {ToOneLine($"{booking.FirstName} {booking.LastName}")}", $"Email: {ToOneLine(booking.Email)}"]);

        if (booking.Phone is not null)
        {
            lines.Add($"Phone: {ToOneLine(booking.Phone)}");
        }

        lines.AddRange(
        [
            "",
            "To approve or cancel it, sign in on the website and open Your bookings. "
                + "To ask the customer something, reply to this email.",
            "",
            "Bad Cousins Photography"
        ]);

        return new EmailMessage(
            photographer.Email, booking.Email, $"New booking on {date}", string.Join("\r\n", lines));
    }

    /// <summary>
    /// Tells the customer that their booking was received. Nobody has checked that the address is theirs, so nothing
    /// else they typed is repeated: otherwise the form could send anyone’s words to a stranger.
    /// </summary>
    public static EmailMessage CreateReceipt(NewBooking booking, PhotographerContact photographer)
    {
        var date = DescribeDate(booking.Date);

        List<string> lines =
        [
            "Hello,",
            "",
            "Thank you for your booking. It isn’t confirmed yet: your photographer will check it, "
                + "and we’ll email you when it is approved or cancelled.",
            "",
            $"Date: {date}",
            $"Time: {DescribeTimes(booking.From, booking.To)}",
            $"Photographer: {ToOneLine(photographer.Name)}"
        ];

        AddEventType(lines, booking);
        lines.AddRange(
        [
            "",
            "If you have any questions, or didn’t make this booking, reply to this email or contact your photographer:",
            ""
        ]);
        lines.AddRange([.. DescribeContact(photographer), "", .. _closing]);

        return new EmailMessage(
            booking.Email, photographer.Email, $"We received your booking for {date}", string.Join("\r\n", lines));
    }

    /// <summary>Tells the customer how to pay the reservation fee, and shows the photographer's QR codes.</summary>
    public static EmailMessage CreateApproval(
        string to,
        PhotographerBooking booking,
        PhotographerContact photographer,
        decimal reservationFee,
        IReadOnlyList<PaymentCode> codes)
    {
        var fee = $"Reservation fee: {Price.Describe(reservationFee)}";
        List<BookingEmailParagraph> shownCodes = [];

        foreach (var code in codes)
        {
            // Nobody could scan a file that is not an image, so its account is left out too.
            if (ImageContentType.Detect(code.Image) is not { } contentType)
            {
                continue;
            }

            shownCodes.Add(new BookingEmailParagraph(
                [$"Pay with: {ToOneLine(code.PaymentType)}", $"Account name: {ToOneLine(code.AccountName)}"],
                new EmailImage($"qr-code-{shownCodes.Count + 1}@badcousins", contentType, code.Image)));
        }

        IReadOnlyList<BookingEmailParagraph> payment = shownCodes.Count == 0
            ? [new([fee, "To find out how to pay it, reply to this email."])]
            :
            [
                new([fee]),
                .. shownCodes,
                new(
                [
                    "If you can’t see a QR code under each account name, turn on pictures in your email app "
                        + "or reply to this email."
                ])
            ];

        return Create(
            to,
            booking,
            photographer,
            "approved",
            "Good news! Your booking is approved.",
            payment,
            "If you have any questions, reply to this email or contact your photographer:");
    }

    public static EmailMessage CreateCancellation(
        string to, PhotographerBooking booking, PhotographerContact photographer) =>
        Create(
            to,
            booking,
            photographer,
            "cancelled",
            "We’re sorry, but your booking is cancelled.",
            [],
            "If you have any questions or would like to book again, reply to this email or contact your photographer:");

    private static EmailMessage Create(
        string to,
        PhotographerBooking booking,
        PhotographerContact photographer,
        string outcome,
        string opening,
        IReadOnlyList<BookingEmailParagraph> payment,
        string invitation)
    {
        var date = DescribeDate(booking.Date);
        var subject = $"Your booking on {date} is {outcome}";

        List<BookingEmailParagraph> paragraphs =
        [
            new([$"Hello {ToOneLine(booking.CustomerName)},"]),
            new([opening]),
            new(
            [
                $"Date: {date}",
                $"Time: {DescribeTimes(booking.From, booking.To)}",
                $"Photographer: {ToOneLine(photographer.Name)}"
            ]),
            .. payment,
            new([invitation]),
            new(DescribeContact(photographer)),
            new(_closing)
        ];

        var text = string.Join("\r\n\r\n", paragraphs.Select(paragraph => string.Join("\r\n", paragraph.Lines)));

        return new EmailMessage(to, photographer.Email, subject, text)
        {
            // Plain text says everything unless there is an image to show.
            Html = paragraphs.Exists(paragraph => paragraph.Image is not null)
                ? BookingEmailHtml.Create(subject, paragraphs)
                : null
        };
    }

    private static void AddEventType(List<string> lines, NewBooking booking)
    {
        if (booking.EventType is not null)
        {
            lines.Add($"Event type: {EventTypeText.Describe(ToOneLine(booking.EventType), booking.Price)}");
        }
    }

    private static List<string> DescribeContact(PhotographerContact photographer)
    {
        List<string> lines = [ToOneLine(photographer.Name), $"Email: {photographer.Email}"];

        if (!string.IsNullOrWhiteSpace(photographer.Phone))
        {
            lines.Add($"Phone: {photographer.Phone}");
        }

        return lines;
    }

    private static string DescribeDate(DateOnly date) => date.ToString("dddd d MMMM yyyy", _english);

    private static string DescribeTimes(TimeOnly from, TimeOnly to) =>
        string.Create(_english, $"{from:h:mm tt} to {to:h:mm tt} ({BookingLength.Describe(to - from)})");

    // Customers type their own names, so a line break in one could add lines that look like ours.
    private static string ToOneLine(string value) =>
        string.Concat(value.Select(c => char.IsControl(c) || c is '\u2028' or '\u2029' ? ' ' : c));
}
