# Booking

The page behind the Book now link. A visitor chooses a date, times and a photographer, enters their details, and the booking is saved.

| Entry point | Result | Code |
|---|---|---|
| `/Book` | Calendars from the current month, and the booking form | `src/BadCousins.Web/Pages/Book.cshtml` |
| `/Book?month=3&year=2027&from=14:00&to=16:00` | Calendars from March 2027, 2:00 PM to 4:00 PM selected | `src/BadCousins.Web/Pages/Book.cshtml.cs` |
| POST `/Book` | Saves the booking and redirects to `/BookingConfirmed`, or shows the form with errors | `BookModel.OnPostAsync` |
| POST `/Book?handler=Months` | Shows other months, keeping what was entered; saves nothing | `BookModel.OnPostMonthsAsync` |
| `/BookingConfirmed` | Date, times and photographer of the booking just made; otherwise redirects to `/Book` | `src/BadCousins.Web/Pages/BookingConfirmed.cshtml` |

## Rules

- Up to three months are shown, starting with the current month by default (Owner request). Test: `GetCalendar_shows_three_months_from_the_current_one_when_nothing_is_requested`.
- Month and year selectors choose the first month shown (Owner request). Test: `GetCalendar_starts_from_the_requested_month`.
- Years run from the current year to two years ahead. Fewer than three months appear when the last year ends. Test: `GetCalendar_shows_fewer_months_when_the_last_year_ends`.
- A missing month or year means the current one. Test: `GetCalendar_uses_the_current_year_or_month_when_one_is_missing`.
- A past or out-of-range month shows the current month and a notice. Test: `GetCalendar_starts_from_the_current_month_when_the_request_is_past_or_out_of_range`. `BookModel` does the same for unreadable values; not tested.
- Weeks start on Sunday (Owner request). Test: `GetCalendar_puts_the_first_day_under_its_weekday`. The weekday headings in `Book.cshtml` must stay in the same order; not tested.
- A From time and a To time are chosen separately, hourly between 9 AM and 9 PM (Owner request). From stops at 8 PM and To starts at 10 AM. Test: `GetTimes_offers_hourly_times_between_nine_am_and_nine_pm`.
- The To time must be after the From time; otherwise From is kept and To is cleared when the months are shown, and a submitted booking is refused. Tests: `Book_refuses_times_when_they_are_not_offered_or_end_before_they_start`, `GetTimes_drops_the_end_time_when_it_is_not_after_the_start_time`.
- A time that is not offered is not selected. Test: `GetTimes_selects_nothing_when_the_requested_times_are_not_offered`. The page then shows a notice; not tested.
- Today is circled and earlier dates are crossed out, with hidden text for screen readers. Today and later dates are radio buttons; the chosen one has a tick.

### Saving a booking

- A visitor chooses a date and time, enters their details, and both are saved: the details in `Customers`, the date and times in `Schedules`, linked by customer ID (Owner request). Test: `Book_saves_the_booking_when_everything_is_valid`.
- The visitor chooses the photographer, and the customer and schedule both use that one (Owner request). The photographer in `Gallery:ExcludedPhotographerId` is not offered (Owner request). Tests: `GetPhotographers_leaves_out_the_excluded_photographer`, `Book_refuses_the_photographer_when_excluded_or_unknown`.
- The date must be today or later, up to the end of the last year offered. Tests: `Book_accepts_the_first_and_last_dates_offered`, `Book_refuses_the_date_when_it_is_past_or_out_of_range`.
- A From time already past today is refused. Test: `Book_refuses_the_start_time_when_it_has_passed_today`.
- First name, last name and email are required; phone is optional. Lengths match the columns. Tests: `Book_returns_an_error_for_each_required_field_when_nothing_is_entered`, `Book_refuses_text_when_it_is_too_long_for_the_columns`.
- A booking that overlaps another for the same photographer is refused and nothing is saved. Back-to-back bookings are allowed. The rule is `BookingOverlap`. Tests: `Book_refuses_the_time_when_it_overlaps_another_booking`, `Book_accepts_back_to_back_bookings`.
- Customer and schedule are saved together or not at all, and simultaneous bookings for one slot save only one. Enforced in `BookingRepository` with a serializable transaction; not tested.
- Every booking adds a new customer, even when the email is already stored, so the page never reveals whether an email is known.
- Errors keep the visitor's entries and appear beside their fields. Not tested.

## Data

Reads `Photographers` and `Schedules`; adds to `Customers` and `Schedules`. `Schedules.Location` and `Notes` are left empty. The confirmation is kept in TempData, an encrypted cookie, so its address shows nothing about the booking.

## Known gaps

- Taken times are not shown; the visitor finds out after submitting.
- Nobody is told about a new booking: no email is sent and no page lists bookings.
- Bookings cannot be changed or cancelled on the site.
- Nothing limits how many bookings one visitor can submit.
- Submitting twice quickly can show the overlap message although the first booking was saved.
- Choosing months that leave out the chosen date clears it, with a notice.
- "Today" is the server's local date, which can differ from the visitor's.
- The To list does not shrink to match the chosen From time, because the page uses no JavaScript. A wrong pair leads to the notice.
- Past months of the current year can be selected in the form; they lead to the notice.
- No automated test covers the page itself.

## Open questions

- Is two years ahead the right range?
- Is refusing overlapping bookings right? It is an assumption, not yet confirmed by the owner.
- Should email be required? The table allows it to be empty; it is required so the business can reply.
