using System.ComponentModel.DataAnnotations;
using BadCousins.Application.Emails;
using BadCousins.Application.Gallery;
using Microsoft.Extensions.Options;

namespace BadCousins.Application.Booking;

internal sealed class BookingService(
    IBookingRepository bookings,
    IBookingCalendarService bookingCalendar,
    IBookingTimeService bookingTimes,
    IPhotographerBookingRepository photographerBookings,
    IEmailSender emails,
    IOptions<GalleryOptions> options) : IBookingService
{
    private static readonly EmailAddressAttribute _emailFormat = new();

    public Task<IReadOnlyList<BookingPhotographer>> GetPhotographersAsync(CancellationToken cancellationToken) =>
        bookings.ListPhotographersExceptAsync(options.Value.ExcludedPhotographerId, cancellationToken);

    public async Task<IReadOnlyList<BookingEventType>> GetEventTypesAsync(
        int photographerId, CancellationToken cancellationToken) =>
        photographerId == options.Value.ExcludedPhotographerId
            ? []
            : await bookings.ListEventTypesAsync(photographerId, cancellationToken);

    public async Task<BookingResult> BookAsync(
        BookingRequest request, CancellationToken cancellationToken)
    {
        var entered = request with
        {
            FirstName = OptionalText.Clean(request.FirstName),
            LastName = OptionalText.Clean(request.LastName),
            Email = OptionalText.Clean(request.Email),
            Phone = OptionalText.Clean(request.Phone)
        };

        var errors = new List<BookingError>();
        CheckDate(entered, errors);
        CheckTimes(entered, errors);
        var isPhotographerListed = await CheckPhotographerAsync(entered, errors, cancellationToken);
        CheckCustomer(entered, errors);
        // Which event types can be chosen is known only once the photographer is.
        var eventType = isPhotographerListed
            ? await CheckEventTypeAsync(entered, errors, cancellationToken)
            : null;

        if (errors.Count > 0)
        {
            return new(errors, IsCustomerEmailed: false);
        }

        var booking = new NewBooking(
            entered.Date!.Value, entered.From!.Value, entered.To!.Value, entered.PhotographerId!.Value,
            entered.FirstName!, entered.LastName!, entered.Email!, entered.Phone, eventType?.Name);

        // Read before saving, so a failure here cannot look like a booking that was not saved.
        var photographer = await photographerBookings.GetPhotographerAsync(booking.PhotographerId, cancellationToken);

        // From here a browser that disconnects must not stop the emails about a booking that is saved.
        if (!await bookings.TryAddAsync(booking, CancellationToken.None))
        {
            return new(
                [new(nameof(BookingRequest.From),
                    "This photographer is already booked during that time. Please choose another time or date.")],
                IsCustomerEmailed: false);
        }

        // Sent together, so a slow mail server keeps the visitor waiting once and not twice.
        var toPhotographer = SendAsync(BookingEmail.CreateNotice(booking, photographer));
        var toCustomer = SendAsync(BookingEmail.CreateReceipt(booking, photographer));
        await Task.WhenAll(toPhotographer, toCustomer);

        return new([], await toCustomer);
    }

    private async Task<bool> SendAsync(EmailMessage email) =>
        EmailAddress.IsValid(email.To) && await emails.SendAsync(email, CancellationToken.None);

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

    private async Task<bool> CheckPhotographerAsync(
        BookingRequest entered, List<BookingError> errors, CancellationToken cancellationToken)
    {
        var photographers = await GetPhotographersAsync(cancellationToken);

        if (photographers.Any(photographer => photographer.Id == entered.PhotographerId))
        {
            return true;
        }

        errors.Add(new(nameof(BookingRequest.PhotographerId), "Choose a photographer from the list."));
        return false;
    }

    /// <summary>Returns the stored event type that was chosen, or null when there is an error or none to choose.</summary>
    private async Task<BookingEventType?> CheckEventTypeAsync(
        BookingRequest entered, List<BookingError> errors, CancellationToken cancellationToken)
    {
        var eventTypes = await GetEventTypesAsync(entered.PhotographerId!.Value, cancellationToken);
        var chosen = eventTypes.SingleOrDefault(eventType => eventType.Id == entered.EventTypeId);

        if (chosen is null && entered.EventTypeId is not null)
        {
            errors.Add(new(
                nameof(BookingRequest.EventTypeId),
                eventTypes.Count > 0
                    ? "That event type isn’t available with this photographer. Please choose another one."
                    : "This photographer has no event types to choose from. Please save your booking again."));
        }
        else if (chosen is null && eventTypes.Count > 0)
        {
            errors.Add(new(nameof(BookingRequest.EventTypeId), "Choose an event type."));
        }

        return chosen;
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
}
