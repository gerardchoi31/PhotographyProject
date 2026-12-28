# Booking

The page behind the Book now link. It shows month calendars and hourly times. Nothing can be booked yet.

| Entry point | Result | Code |
|---|---|---|
| `/Book` | Calendars from the current month | `src/BadCousins.Web/Pages/Book.cshtml` |
| `/Book?month=3&year=2027&time=14:00` | Calendars from March 2027, 2:00 PM selected | `src/BadCousins.Web/Pages/Book.cshtml.cs` |

## Rules

- Up to three months are shown, starting with the current month by default (Owner request). Test: `GetCalendar_shows_three_months_from_the_current_one_when_nothing_is_requested`.
- Month and year selectors choose the first month shown (Owner request). Test: `GetCalendar_starts_from_the_requested_month`.
- Years run from the current year to two years ahead. Fewer than three months appear when the last year ends. Test: `GetCalendar_shows_fewer_months_when_the_last_year_ends`.
- A missing month or year means the current one. Test: `GetCalendar_uses_the_current_year_or_month_when_one_is_missing`.
- A past or out-of-range month shows the current month and a notice. Test: `GetCalendar_starts_from_the_current_month_when_the_request_is_past_or_out_of_range`. `BookModel` does the same for unreadable values; not tested.
- Weeks start on Sunday (Owner request). Test: `GetCalendar_puts_the_first_day_under_its_weekday`. The weekday headings in `Book.cshtml` must stay in the same order; not tested.
- Times are hourly from 9 AM to 9 PM, both included (Owner request). Closing time is also 9 PM (Owner request), so 9 PM is offered on purpose. Test: `GetTimes_offers_every_hour_from_nine_am_to_nine_pm`.
- A time that is not offered is not selected. Test: `GetTimes_selects_nothing_when_the_requested_time_is_not_offered`. The page then shows a notice; not tested.
- Today is circled and earlier dates are crossed out, with hidden text for screen readers. The dates are not links.

## Data

None. The selections are only in the URL. The page does not use the `Schedules` table.

## Known gaps

- Booking submission is not built: no date choice, availability, customer details or saving.
- The time is not linked to a date, so times already past today can be chosen.
- "Today" is the server's local date, which can differ from the visitor's.
- Past months of the current year can be selected in the form; they lead to the notice.
- No automated test covers the page itself.

## Open questions

- Is two years ahead the right range?
