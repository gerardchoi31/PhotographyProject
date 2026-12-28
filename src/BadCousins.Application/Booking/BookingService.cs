using System.ComponentModel.DataAnnotations;
using BadCousins.Application.Gallery;
using Microsoft.Extensions.Options;

namespace BadCousins.Application.Booking;

internal sealed class BookingService(
    IBookingRepository bookings,
    IBookingCalendarService bookingCalendar,
    IBookingTimeService bookingTimes,
    IOptions<GalleryOptions> options) : IBookingService
{
    private static readonly EmailAddressAttribute _emailFormat = new();

    public Task<IReadOnlyList<BookingPhotographer>> GetPhotographersAsync(CancellationToken cancellationToken) =>
        bookings.ListPhotographersExceptAsync(options.Value.ExcludedPhotographerId, cancellationToken);

    public async Task<IReadOnlyList<BookingError>> BookAsync(
        BookingRequest request, CancellationToken cancellationToken)
    {
        var entered = request with
        {
            FirstName = Clean(request.FirstName),
            LastName = Clean(request.LastName),
            Email = Clean(request.Email),
            Phone = Clean(request.Phone),
            EventType = Clean(request.EventType)
        };

        var errors = new List<BookingError>();
        CheckDate(entered, errors);
        CheckTimes(entered, errors);
        await CheckPhotographerAsync(entered, errors, cancellationToken);
        CheckCustomer(entered, errors);

        if (errors.Count > 0)
        {
            return errors;
        }

        var booking = new NewBooking(
            entered.Date!.Value, entered.From!.Value, entered.To!.Value, entered.PhotographerId!.Value,
            entered.FirstName!, entered.LastName!, entered.Email!, entered.Phone, entered.EventType);

        return await bookings.TryAddAsync(booking, cancellationToken)
            ? []
            : [new(nameof(BookingRequest.From),
                "This photographer is already booked during that time. Please choose another time or date.")];
    }

    private void CheckDate(BookingRequest entered, List<BookingError> errors)
    {
        if (entered.Date is not { } date)
        {
            errors.Add(new(nameof(BookingRequest.Date), "Choose a date."));
        }
        else if (!bookingCalendar.IsDateAvailable(date))
        {
            errors.Add(new(nameof(BookingRequest.Date), "That date isn’t available. Please choose another one."));
        }
    }

    private void CheckTimes(BookingRequest entered, List<BookingError> errors)
    {
        var times = bookingTimes.GetTimes(entered.From, entered.To);

        if (entered.From is not { } from)
        {
            errors.Add(new(nameof(BookingRequest.From), "Choose a from time."));
        }
        else if (!times.FromTimes.Contains(from))
        {
            errors.Add(new(nameof(BookingRequest.From), "That from time isn’t available. Please choose another one."));
        }
        else if (entered.Date is { } date && bookingTimes.HasPassedToday(date, from))
        {
            errors.Add(new(nameof(BookingRequest.From), "That time has already passed today. Please choose a later one."));
        }

        if (entered.To is not { } to)
        {
            errors.Add(new(nameof(BookingRequest.To), "Choose a to time."));
        }
        else if (!times.ToTimes.Contains(to))
        {
            errors.Add(new(nameof(BookingRequest.To), "That to time isn’t available. Please choose another one."));
        }
        else if (to <= entered.From)
        {
            errors.Add(new(nameof(BookingRequest.To), "Choose a to time that is after the from time."));
        }
    }

    private async Task CheckPhotographerAsync(
        BookingRequest entered, List<BookingError> errors, CancellationToken cancellationToken)
    {
        var photographers = await GetPhotographersAsync(cancellationToken);

        if (!photographers.Any(photographer => photographer.Id == entered.PhotographerId))
        {
            errors.Add(new(nameof(BookingRequest.PhotographerId), "Choose a photographer from the list."));
        }
    }

    private static void CheckCustomer(BookingRequest entered, List<BookingError> errors)
    {
        CheckText(nameof(BookingRequest.FirstName), entered.FirstName, "first name", BookingRequest.NameMaxLength, errors);
        CheckText(nameof(BookingRequest.LastName), entered.LastName, "last name", BookingRequest.NameMaxLength, errors);
        CheckText(nameof(BookingRequest.Email), entered.Email, "email", BookingRequest.EmailMaxLength, errors);

        if (entered.Email is { Length: <= BookingRequest.EmailMaxLength } email && !_emailFormat.IsValid(email))
        {
            errors.Add(new(nameof(BookingRequest.Email), "Enter an email address like name@example.com."));
        }

        if (entered.Phone is not null)
        {
            CheckText(nameof(BookingRequest.Phone), entered.Phone, "phone number", BookingRequest.PhoneMaxLength, errors);
        }

        if (entered.EventType is not null)
        {
            CheckText(nameof(BookingRequest.EventType), entered.EventType, "event type", BookingRequest.EventTypeMaxLength, errors);
        }
    }

    private static void CheckText(
        string field, string? value, string label, int maxLength, List<BookingError> errors)
    {
        if (value is null)
        {
            errors.Add(new(field, $"Enter your {label}."));
        }
        else if (value.Length > maxLength)
        {
            errors.Add(new(field, $"Your {label} must be {maxLength} characters or fewer."));
        }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
