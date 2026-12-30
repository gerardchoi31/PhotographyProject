using System.ComponentModel.DataAnnotations;

namespace BadCousins.Application.Booking;

/// <summary>Turns what the visitor entered into a booking that can be saved, or says what to correct.</summary>
internal sealed class BookingRequestChecker(
    BookingCatalog catalog, IBookingCalendarService bookingCalendar, IBookingTimeService bookingTimes)
{
    private static readonly EmailAddressAttribute _emailFormat = new();

    public async Task<BookingCheck> CheckAsync(BookingRequest request, CancellationToken cancellationToken)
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
        var isPhotographerListed = await CheckPhotographerAsync(entered, errors, cancellationToken);
        // Which event types can be chosen is known only once the photographer is, and the end only once both are.
        var (eventType, hours) = isPhotographerListed
            ? await CheckEventTypeAsync(entered, errors, cancellationToken)
            : (null, null);
        var to = CheckStart(entered, hours, errors);
        CheckCustomer(entered, errors);

        if (errors.Count > 0)
        {
            return new(null, errors);
        }

        var booking = new NewBooking(
            entered.Date!.Value, entered.From!.Value, to!.Value, entered.PhotographerId!.Value,
            entered.FirstName!, entered.LastName!, entered.Email!, entered.Phone, eventType?.Name, eventType?.Price);

        return new(booking, []);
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

    /// <summary>Returns when the booking ends, or null when there is an error or its hours are not known.</summary>
    private TimeOnly? CheckStart(BookingRequest entered, int? hours, List<BookingError> errors)
    {
        if (entered.From is not { } from)
        {
            errors.Add(new(nameof(BookingRequest.From), "Choose a start time."));
        }
        else if (!bookingTimes.GetStartTimes().Contains(from))
        {
            errors.Add(new(nameof(BookingRequest.From), "That start time isn’t available. Please choose another one."));
        }
        else if (entered.Date is { } date && bookingTimes.HasPassedToday(date, from))
        {
            errors.Add(new(nameof(BookingRequest.From), "That time has already passed today. Please choose a later one."));
        }
        else if (hours is { } length)
        {
            if (bookingTimes.GetEnd(from, length) is { } to)
            {
                return to;
            }

            errors.Add(new(
                nameof(BookingRequest.From), "That start time is too late for this booking. Please choose an earlier one."));
        }

        return null;
    }

    private async Task<bool> CheckPhotographerAsync(
        BookingRequest entered, List<BookingError> errors, CancellationToken cancellationToken)
    {
        var photographers = await catalog.ListPhotographersAsync(cancellationToken);

        if (photographers.Any(photographer => photographer.Id == entered.PhotographerId))
        {
            return true;
        }

        errors.Add(new(nameof(BookingRequest.PhotographerId), "Choose a photographer from the list."));
        return false;
    }

    /// <summary>
    /// Returns the stored event type that was chosen, or null when there is an error or none to choose, and how many
    /// hours the booking lasts, or null when there is an error.
    /// </summary>
    private async Task<(BookingEventType? EventType, int? Hours)> CheckEventTypeAsync(
        BookingRequest entered, List<BookingError> errors, CancellationToken cancellationToken)
    {
        var eventTypes = await catalog.ListEventTypesAsync(entered.PhotographerId!.Value, cancellationToken);
        var chosen = eventTypes.SingleOrDefault(eventType => eventType.Id == entered.EventTypeId);

        if (chosen is null && entered.EventTypeId is not null)
        {
            errors.Add(new(
                nameof(BookingRequest.EventTypeId),
                eventTypes.Count > 0
                    ? "That event type isn’t available with this photographer. Please choose another one."
                    : "This photographer has no event types to choose from. Please save your booking again."));
            return (null, null);
        }

        if (chosen is null && eventTypes.Count > 0)
        {
            errors.Add(new(nameof(BookingRequest.EventTypeId), "Choose an event type."));
            return (null, null);
        }

        return (chosen, BookingLength.GetHours(chosen));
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
