# Booking

The page behind the Book now link. It shows month calendars and hourly times. Nothing can be booked yet.

| Entry point | Result | Code |
|---|---|---|
| `/Book` | Calendars from the current month | `src/BadCousins.Web/Pages/Book.cshtml` |
| `/Book?month=3&year=2027&from=14:00&to=16:00` | Calendars from March 2027, 2:00 PM to 4:00 PM selected | `src/BadCousins.Web/Pages/Book.cshtml.cs` |

## Rules

- Up to three months are shown, starting with the current month by default (Owner request). Test: `GetCalendar_shows_three_months_from_the_current_one_when_nothing_is_requested`.
- Month and year selectors choose the first month shown (Owner request). Test: `GetCalendar_starts_from_the_requested_month`.
- Years run from the current year to two years ahead. Fewer than three months appear when the last year ends. Test: `GetCalendar_shows_fewer_months_when_the_last_year_ends`.
- A missing month or year means the current one. Test: `GetCalendar_uses_the_current_year_or_month_when_one_is_missing`.
- A past or out-of-range month shows the current month and a notice. Test: `GetCalendar_starts_from_the_current_month_when_the_request_is_past_or_out_of_range`. `BookModel` does the same for unreadable values; not tested.
- Weeks start on Sunday (Owner request). Test: `GetCalendar_puts_the_first_day_under_its_weekday`. The weekday headings in `Book.cshtml` must stay in the same order; not tested.
- A From time and a To time are chosen separately, hourly between 9 AM and 9 PM (Owner request). From stops at 8 PM and To starts at 10 AM. Test: `GetTimes_offers_hourly_times_between_nine_am_and_nine_pm`.
- The To time must be after the From time; otherwise From is kept and To is cleared. Test: `GetTimes_drops_the_end_time_when_it_is_not_after_the_start_time`.
- A time that is not offered is not selected. Test: `GetTimes_selects_nothing_when_the_requested_times_are_not_offered`. The page then shows a notice; not tested.
- Today is circled and earlier dates are crossed out, with hidden text for screen readers. The dates are not links.

## Data

None. The selections are only in the URL. The page does not use the `Schedules` table.

## Known gaps

- Booking submission is not built: no date choice, availability, customer details or saving.
- The times are not linked to a date, so times already past today can be chosen.
- "Today" is the server's local date, which can differ from the visitor's.
- The To list does not shrink to match the chosen From time, because the page uses no JavaScript. A wrong pair leads to the notice.
- Past months of the current year can be selected in the form; they lead to the notice.
- No automated test covers the page itself.

## Open questions

- Is two years ahead the right range?
