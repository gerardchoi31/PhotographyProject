using System.Net;
using BadCousins.Application.Emails;

namespace BadCousins.Application.Booking;

/// <summary>Writes the HTML version of an email about a booking, from the same paragraphs as the plain text.</summary>
internal static class BookingEmailHtml
{
    public static EmailHtml Create(string title, IReadOnlyList<BookingEmailParagraph> paragraphs)
    {
        // Styles are inline because email apps drop style sheets. The background is white so that a QR code can
        // still be scanned when the app is dark.
        var body = $"""
            <!DOCTYPE html>
            <html lang="en">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <meta name="color-scheme" content="light">
            <title>{WebUtility.HtmlEncode(title)}</title>
            </head>
            <body style="margin:0;background-color:#ffffff">
            <div style="padding:16px;background-color:#ffffff;color:#222222;font-family:Arial,sans-serif;font-size:16px;line-height:1.5;overflow-wrap:anywhere">
            {string.Join("\r\n", paragraphs.Select(Describe))}
            </div>
            </body>
            </html>
            """;

        return new EmailHtml(
            body.ReplaceLineEndings("\r\n"),
            paragraphs.Select(paragraph => paragraph.Image).OfType<EmailImage>().ToList());
    }

    private static string Describe(BookingEmailParagraph paragraph)
    {
        // Customers type their own names, so every line is encoded.
        var lines = paragraph.Lines.Select(WebUtility.HtmlEncode).ToList();
        var text = $"""<p style="margin:0 0 16px">{string.Join("<br>\r\n", lines)}</p>""";

        return paragraph.Image is null
            ? text
            : $"""
                {text}
                <p style="margin:0 0 16px"><img src="cid:{paragraph.Image.ContentId}" alt="QR code. {string.Join(". ", lines)}" width="360" style="display:block;width:100%;max-width:360px;height:auto;background-color:#ffffff"></p>
                """;
    }
}
