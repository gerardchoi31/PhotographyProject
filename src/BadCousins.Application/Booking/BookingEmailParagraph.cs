using BadCousins.Application.Emails;

namespace BadCousins.Application.Booking;

/// <summary>Lines of an email that belong together. Only the HTML version shows the image, below the lines.</summary>
internal sealed record BookingEmailParagraph(IReadOnlyList<string> Lines, EmailImage? Image = null);
