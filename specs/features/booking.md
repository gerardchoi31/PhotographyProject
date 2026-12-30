# Booking

The page behind the Book now links. A visitor chooses a photographer, unless their link already named one, then an event type, a date and a start time that are free, presses Book, enters their details in a popup, and the booking is saved.

| Entry point | Result | Code |
|---|---|---|
| `/Book` | Event types, calendars from the current month, times, and a Book button that opens the details popup | `src/BadCousins.Web/Pages/Book.cshtml` |
| `/Book?month=3&year=2027&from=14:00` | Calendars from March 2027, 2:00 PM start selected | `src/BadCousins.Web/Pages/Book.cshtml.cs` |
| `/Book?photographerId={token}` | The same page, locked to the photographer in the token | `src/BadCousins.Web/Pages/Book.cshtml.cs` |
| POST `/Book` | Saves the booking and redirects to `/BookingConfirmed`, or shows the form with errors | `BookModel.OnPostAsync` |
| POST `/Book?handler=Months` | Show months and Show times: shows other months and the free hours, keeping what was entered; saves nothing | `BookModel.OnPostMonthsAsync` |
| `/BookingConfirmed` | Date, times photographer, event type and price of the booking just made, and whether the customer was emailed; otherwise redirects to `/Book` | `src/BadCousins.Web/Pages/BookingConfirmed.cshtml` |

## Rules

- Up to two months are shown, starting with the current month by default (Owner request). Test: `GetCalendar_shows_two_months_from_the_current_one_when_nothing_is_requested`.
- Month and year selectors choose the first month shown (Owner request). Test: `GetCalendar_starts_from_the_requested_month`.
- Years run from the current year to two years ahead. Only one month appears when the last year ends, in its December. Test: `GetCalendar_shows_fewer_months_when_the_last_year_ends`.
- A missing month or year means the current one. Test: `GetCalendar_uses_the_current_year_or_month_when_one_is_missing`.
- A past or out-of-range month shows the current month and a notice. Test: `GetCalendar_starts_from_the_current_month_when_the_request_is_past_or_out_of_range`. `BookModel` does the same for unreadable values; not tested.
- Weeks start on Sunday (Owner request). Test: `GetCalendar_puts_the_first_day_under_its_weekday`. The weekday headings in `Book.cshtml` must stay in the same order; not tested.
- The visitor chooses only a start time, hourly from 9 AM to 8 PM (Owner request). Test: `GetStartTimes_offers_hourly_times_from_nine_am_to_eight_pm`.
- The end is the start plus the event type's hours (Owner request), worked out from the database when the booking is saved. An end in the address or the form is ignored. Tests: `Book_saves_the_end_from_the_event_types_hours`, `End_time_is_ignored_when_the_address_or_the_form_has_one`.
- A photographer without event types is booked for 2 hours (Owner request), `BookingLength.HoursWithoutEventType`. Test: `Book_saves_no_event_type_when_the_photographer_has_none`.
- A booking must end by 9 PM (Owner request), so a 2-hour event starts at 7 PM at the latest and a 12-hour one only at 9 AM. Tests: `GetEnd_is_missing_when_the_booking_would_end_after_nine_pm`, `Book_refuses_the_start_time_when_the_event_would_end_after_closing`.
- A start time that is not offered is not selected, and the page shows a notice. A submitted one is refused, like a missing or unreadable one. Tests: `GetAvailability_keeps_the_requested_start_only_when_the_event_fits`, `Book_refuses_the_start_time_when_it_is_not_offered`, `Booking_is_refused_when_the_start_time_is_missing_or_unreadable`.
- Today is circled. Earlier and fully booked dates are crossed out, with hidden text that says which. Other dates are radio buttons; the chosen one has a tick.

### Taken times and fully booked dates

- Each booking also keeps the hour after its end, so the photographer can rest and travel (Owner request). That hour only blocks time: the saved and displayed end, and the length in emails, leave it out (Owner request). It may run past closing time and never affects the next day. Test: `GetAvailability_takes_nothing_the_next_day_when_a_booking_ends_at_closing_time`.
- A new booking needs its own hour too, so it must end at least an hour before the photographer's next one (Owner request). After a 2 PM to 4 PM booking, a 2-hour event cannot start from 12 PM to 4 PM, but can at 11 AM or 5 PM.
- `BookingOverlap` holds this rule and its length, for both the crossed-out hours and the check on saving. It adds the hour to the time being offered or booked, not to the saved one, because `TimeOnly` starts again from zero at midnight. Test: `GetAvailability_offers_a_time_only_when_saving_accepts_it`.
- Taken times for the chosen photographer and date are crossed out (Owner request) and cannot be chosen. A start is taken when the whole event from there would overlap another booking or leave no rest between the two. The page says such a time is not available, not that it is booked, because it can be only the rest. Tests: `GetAvailability_takes_every_hour_that_a_booking_overlaps_or_needs_for_rest`, `GetAvailability_crosses_out_each_start_that_the_whole_event_does_not_fit`, `Times_taken_by_a_booking_and_its_rest_are_crossed_out_alike`, `GetAvailability_ignores_bookings_for_another_photographer_or_date`.
- A start from which the event would end after 9 PM is crossed out too, with hidden text that says so.
- A date with no start that fits the event type is crossed out (Owner request) and cannot be chosen. The page says it has no free times, because a shorter event may still fit. Tests: `Date_is_crossed_out_when_no_start_fits_the_event_type`, `GetAvailability_marks_a_date_fully_booked_when_one_booking_fills_it`, `GetAvailability_marks_a_date_fully_booked_only_when_several_bookings_fill_it`.
- Hours that have already started today are crossed out too, by the same rule that refuses them on saving: `IBookingTimeService.HasPassedToday`. Test: `GetAvailability_passes_only_the_hours_that_started_before_now`.
- Today is fully booked when the hours left that are early enough are taken. When none is left it is crossed out with "no times left today" instead. Tests: `GetAvailability_marks_today_fully_booked_when_the_hours_left_are_taken`, `GetAvailability_says_today_has_passed_when_every_hour_has_started`, `GetAvailability_says_today_has_passed_when_the_hours_left_are_too_late_for_the_event`.
- Until a photographer is chosen, nothing is crossed out for bookings and the page says to choose one. Test: `GetAvailability_takes_nothing_when_no_photographer_is_chosen`.
- Until an event type is chosen, the page asks for one and crosses out only what does not fit the photographer's shortest event type. Tests: `Page_asks_for_an_event_type_until_one_is_chosen`, `GetAvailability_uses_the_shortest_event_type_until_one_of_the_photographers_is_chosen`.
- A date or time that stops being free, for example after changing photographer or event type, is cleared with a notice. Tests: `Start_time_is_cleared_with_a_notice_when_the_event_type_no_longer_fits_it`, `GetAvailability_selects_nothing_when_the_date_is_fully_booked`.
- The page shows only that a time is not available. `TakenTime` holds a date and a booking's own times, without the rest, nothing about the customer.
- `BookingOverlap.TakingUpTimeOf` decides which schedules take up time, for both the crossed-out hours and the check on saving. A cancelled one does not, so its hours are free again (Owner request). Test: `GetAvailability_frees_the_hours_when_the_booking_there_is_cancelled`. One the photographer has not approved still takes up its time. A new condition goes only there.
- `wwwroot/js/booking.js` posts the photographer, event type, date and start time to `?handler=Months` when one changes, and replaces the calendars, hours and event types. It never sends the visitor's details, and it keeps focus and scroll position. Without it, Show times does the same. Not tested.

### Photographer from a Book now link

- The `photographerId` in the address is an encrypted token; see "IDs in addresses" in `architecture.md`. Test: `Addresses_hold_no_plain_ids`.
- With a bookable photographer in the address, the booking is locked to that photographer (Owner request). The heading names them and there is no Photographer selector. Test: `Photographer_is_locked_when_the_link_has_their_token`.
- The lock stays after Show months and after a refused booking, because the form posts to an address with the same token. Tests: `Photographer_stays_locked_when_other_months_are_shown`, `Photographer_stays_locked_when_the_booking_is_refused`.
- The address wins: a different photographer ID in the submitted form is ignored, so the name shown is always the one booked. Test: `Booking_is_for_the_locked_photographer_when_the_form_names_another`.
- To change photographer, the visitor goes back to the home page and follows another link.
- A token that cannot be read, a plain number, and an unknown or excluded photographer lock nothing: the page shows a notice and the selector. Tests: `Photographer_is_not_locked_when_the_token_is_bad`, `Photographer_is_not_locked_when_excluded_or_unknown`.

### Details popup

- Book opens a popup that asks for the visitor's details, with Save and Cancel (Owner request). It is a modal `<dialog>` in the booking form, opened by `wwwroot/js/booking.js`, and it shows the date, start and end, photographer and event type being booked. The script works out the end from the hours in the page, because the server gives the same ones to both. Only when the server opens it is tested.
- With a photographer, event type, date or time missing, Book opens nothing. An event type counts only when the photographer has any. It shows a message beside each missing choice and moves focus to the first. The messages repeat those in `BookingRequestChecker`.
- Save checks the fields in the browser, then posts to `/Book`. A repeated press is ignored until the page changes, for up to 15 seconds, so a stopped request doesn't leave Save disabled.
- Cancel and Escape close the popup, save nothing and keep the choices and typed details. While a booking is being saved they do nothing. Pressing outside the popup never closes it.
- After a refusal, the popup opens again only if a details field has an error (`BookModel.HasDetailsError`). It then also lists any errors about the photographer, event type, date or start time (`BookModel.ChoiceErrors`). Otherwise it stays closed. The page lists every error in both cases. Tests: `Event_type_error_is_repeated_in_the_popup_when_a_detail_has_an_error_too`, `Booking_is_refused_when_no_event_type_is_chosen`.
- If a choice is cleared while the popup is open, Save closes it and points to the missing choice.
- Enter does the same as Book on a date or time, and the same as Save in a details field, through a hidden first button in the form.
- Both Book buttons have `formnovalidate`. Without it, the empty fields in the closed popup would block them without a message.
- Without JavaScript, `@media (scripting: none)` in `site.css` shows the details as part of the page, with Save and without Book and Cancel. If only the script fails to load, Book posts the form and the refused page has the popup open.

### Event types and prices

- The selector is on the page itself, after the photographer and before the calendars and times, not in the popup (Owner request). Test: `Event_types_are_between_the_photographer_and_the_times_outside_the_popup`.
- Each event type has a length in hours, `EventType.Hours`, which decides when the booking ends. The selector shows it after the price, and the home page's price table below it (Owner request). The event type line in emails leaves it out. Test: `Event_types_are_the_locked_photographers_in_order_with_their_prices`.
- A saved booking keeps its end when the event type's hours change later, because the end is stored with it.
- The visitor chooses from the photographer's own event types instead of typing one, and sees the price before booking (Owner request). They are listed in the order they were added. Tests: `GetEventTypes_lists_the_photographers_own_with_a_price_when_there_is_a_rate`, `Event_types_are_the_locked_photographers_in_order_with_their_prices`.
- Each option has the name, the fixed price in Philippine pesos and the length, such as "Wedding (₱30,000), 2 hours". Decimals appear only when there are any, and the format does not depend on the culture. The home page's price table uses the same format, from `Price` in `src/BadCousins.Application/Booking`. Test: `Prices_look_the_same_whatever_the_servers_culture_is`.
- An event type without a rate is listed without a price, and can be booked. Test: `Book_saves_the_stored_name_when_the_event_type_has_no_price`.
- Choosing one is required when the photographer has any. When they have none, the field is left out and the booking is saved without one. Tests: `Book_refuses_the_booking_when_no_event_type_is_chosen`, `Event_type_is_left_out_when_the_photographer_has_none`, `Booking_is_saved_without_an_event_type_when_the_photographer_has_none`.
- The form sends only the event type's ID. `BookingRequestChecker` refuses one that is not the booked photographer's, and takes the name to save from the database. Tests: `Book_refuses_the_event_type_when_it_is_another_photographers_or_unknown`, `Book_refuses_an_event_type_when_the_photographer_has_none`, `Booking_saves_the_stored_name_when_the_form_sends_a_name_and_price`.
- Until a photographer is chosen, the page says to choose one. Test: `Event_types_wait_for_a_photographer_when_none_is_chosen`.
- When the photographer changes, `booking.js` replaces the list together with the times, and a choice the new photographer doesn't have is dropped. Show times does the same without it. Test, for Show times only: `Event_types_follow_the_photographer_when_times_are_shown`.
- `booking.js` repeats the choice, its price and its length at the top of the popup. Without it, the selector itself shows them. The server does not write that line, because without the script it would go out of date when the choice changes. Not tested.
- A refused booking keeps the choice. Test: `Event_type_stays_chosen_when_the_booking_is_refused`.

### Saving a booking

- A visitor chooses a date and time, enters their details, and Save stores both: the details in `Customers`, the date and times in `Schedules`, linked by customer ID (Owner request). Test: `Book_saves_the_booking_when_everything_is_valid`.
- Without a lock, the visitor chooses the photographer (Owner request). Either way, the customer and schedule both use that one (Owner request). The photographer in `Gallery:ExcludedPhotographerId` is not offered (Owner request). Tests: `GetPhotographers_leaves_out_the_excluded_photographer`, `Book_refuses_the_photographer_when_excluded_or_unknown`.
- The date must be today or later, up to the end of the last year offered. Tests: `Book_accepts_the_first_and_last_dates_offered`, `Book_refuses_the_date_when_it_is_past_or_out_of_range`.
- Dates and times in the form are read the same way whatever the server's culture or the browser's language; see "Language and formats" in `architecture.md`. Tests: `Booking_is_saved_whatever_the_servers_culture_is`, `Booking_is_saved_when_the_browser_asks_for_another_culture`.
- A start time already past today is refused. Test: `Book_refuses_the_start_time_when_it_has_passed_today`.
- First name, last name and email are required; phone is optional. For the event type, see above. Email is required so the business can reply (Owner request). Lengths match the columns. Tests: `Book_returns_an_error_for_each_required_field_when_nothing_is_entered`, `Book_refuses_text_when_it_is_too_long_for_the_columns`.
- The event type's name is saved with the customer (Owner request), and its price at that moment with the schedule (Owner request). Both are read from the database, never from the form. Tests: `Booking_saves_the_stored_name_when_the_form_sends_a_name_and_price`, `Book_saves_the_booking_when_everything_is_valid`.
- A booking that overlaps another for the same photographer, or leaves less than an hour between the two, is refused and nothing is saved (Owner request). A cancelled booking leaves its time and its extra hour free (Owner request). Bookings saved before this rule keep their times, even back to back, and also block their extra hour. The message suggests another time or date, not another photographer, so it is true on a locked page too. The rule is `BookingOverlap`. Tests: `Book_refuses_the_time_when_it_overlaps_another_booking`, `Book_refuses_the_time_when_it_leaves_no_rest_between_bookings`, `Book_accepts_the_time_when_it_leaves_an_hour_of_rest`, `Book_accepts_the_time_when_the_booking_there_is_cancelled`, `Book_suggests_only_another_time_or_date_when_the_time_is_taken`.
- Customer and schedule are saved together or not at all, and simultaneous bookings that overlap or leave no rest between them save only one. Enforced in `BookingRepository` with a serializable transaction. Tests: `TryAdd_saves_the_customer_and_schedule_together`, `TryAdd_saves_only_one_booking_when_two_without_rest_between_them_arrive_together`.
- Every booking adds a new customer, even when the email is already stored, so the page never reveals whether an email is known.
- Errors keep the visitor's entries, except a date or time that is no longer free, and appear beside their fields. The hours are loaded again after a refusal. Tests cover the event type and email being kept, and the messages beside the event type and start time: `Event_type_stays_chosen_when_the_booking_is_refused`, `Booking_is_refused_when_the_network_has_reached_the_limit`, `Booking_is_refused_when_no_event_type_is_chosen`, `Booking_is_refused_when_the_start_time_is_missing_or_unreadable`. The rest is not tested.
- After the browser's Back button, the photographer, date and times are chosen again, because browsers would restore them by position and could select different ones. A page the browser kept as it was refreshes its free times instead. Not tested.

### Limit on bookings

- Each network address can save 5 bookings in 24 hours, so nobody can fill a calendar or send many emails through the form (Owner request; the number and the period were not specified). After that the page says to try again tomorrow and keeps the entries. Test: `Booking_is_refused_when_the_network_has_reached_the_limit`.
- Refused bookings do not count, and requests at the same moment cannot pass the limit together. `BookingLimit` in `src/BadCousins.Web/Limits` takes a place before saving and gives it back when nothing is saved. Tests: `GiveBack_frees_one_place`, `Take_never_passes_the_limit_when_requests_come_together`.
- IPv6 addresses count by their /64 network, because one customer usually has all of it. Test: `Take_counts_addresses_of_one_customer_together`.
- The count is kept in memory, by address only, and forgotten after 24 hours. Test: `Take_is_allowed_again_as_each_place_expires`.

### Emails about a new booking

- Once a booking is saved, the photographer and the customer are each emailed (Owner request). Tests: `Book_emails_the_photographer_the_customers_details_when_it_is_saved`, `Book_emails_the_customer_that_it_is_not_confirmed_yet_when_it_is_saved`, `Book_sends_the_emails_only_after_the_booking_is_saved`, `Book_sends_nothing_when_the_booking_is_refused`.
- The photographer’s email has the date, times with the length, such as "2:00 PM to 4:00 PM (2 hours)" (Owner request), event type with its price, and the customer’s details, and a reply goes to the customer. Line breaks in what the customer typed become spaces. Test: `Book_keeps_typed_text_on_one_line_when_it_contains_line_breaks`.
- The customer’s email says the booking is not confirmed yet, and a reply goes to the photographer. It repeats nothing the visitor typed, not even their name, because nobody has checked that the address is theirs. Test: `Book_repeats_nothing_typed_to_the_customer_because_the_address_may_be_someone_elses`.
- A failed email does not undo the booking. The confirmation page says whether the mail server accepted the customer’s email. Tests: `Book_keeps_the_booking_when_the_emails_fail`, `Confirmation_says_whether_the_customer_was_emailed`.
- An invalid photographer address does not stop the customer’s email. Test: `Book_still_emails_the_customer_when_the_photographers_address_is_invalid`.
- A browser that disconnects during the save stops neither the save nor the emails. Test: `Book_still_saves_and_emails_when_the_browser_disconnects_during_the_save`.
- Both are sent at the same time, so a mail server that does not answer delays the confirmation by up to 10 seconds, not 20. Save stays disabled for longer than that.
- The customer’s email gives the times and length in the same way. The length comes from the booking’s own start and end, without the hour of rest. Test: `Describe_gives_the_hours_and_any_minutes`.
- Settings and how emails are sent: see "Emails to customers" in `photographer-bookings.md`.

## Data

Reads `Photographers`, `Schedules`, `EventType` and `Rates`; adds to `Customers` and `Schedules`. `Schedules.Location` and `Notes` are left empty. The confirmation is kept in TempData, an encrypted cookie, so its address shows nothing about the booking.

## Known gaps

- A price can change between opening the page and saving. The new price is saved without a notice, and the customer first sees it on the confirmation page and in their email.
- The hours of an event type can change in the same way. The booking is then saved with the new end, which the customer first sees on the confirmation page.
- A time can be taken after the page is loaded; the visitor then finds out after submitting.
- If the photographer’s email about a new booking fails, nobody is told. The photographer still sees the booking on `/Bookings` after signing in.
- Visitors cannot change or cancel a booking on the site. The photographer can approve or cancel it; see `photographer-bookings.md`.
- The limit on bookings is by network address. Someone with many addresses can pass it, restarting the site resets it, and customers who share an address, such as on some mobile networks, share the 5 bookings.
- Behind a reverse proxy, all visitors would share the 5 bookings until forwarded headers are configured.
- Submitting twice can say the time isn’t available although the first booking was saved: without JavaScript, or when saving takes more than 15 seconds.
- Choosing months that leave out the chosen date clears it, with a notice.
- "Today" is the server's local date, which can differ from the visitor's.
- Without JavaScript, the hours match the last date, photographer and event type only after Show times is pressed. The event types also appear only then, or after a refused booking, unless the page is locked to a photographer.
- Past months of the current year can be selected in the form; they lead to the notice.
- The tests of the page itself cover the photographer from a Book now link, times that are not available, dates with no free times, event types, the notices for an unavailable photographer, a chosen date with no free times and a cleared start time, the request to choose an event type, and saved bookings and their confirmation. The page’s other notices, the script and what it does with the popup have none.

## Open questions

- Is two years ahead the right range?
