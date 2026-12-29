# Frequently asked questions

The last section of the home page, headed "FAQ" (Owner request). Five questions, closed at first, answered from the database (Owner request).

| Entry point | Result | Code |
|---|---|---|
| `/` | The questions section | `src/BadCousins.Web/Pages/Dashboard.cshtml` |

## Rules

- The questions, in order: events, prices, photographers, locations, how to book. They use `<details>`, so they need no script. Test: `Questions_come_last_on_the_page_and_start_closed`.
- Answers cover every photographer who can be booked, with or without a picture. The one in `Gallery:ExcludedPhotographerId` is left out (Owner request). Tests: `GetAnswers_excludes_the_configured_photographer`, `Answers_come_from_every_photographer_except_the_excluded_one`. The filter is in `FaqRepository`; not tested.
- Event types are listed once each, in the order they were added. Capitals and surrounding spaces are ignored. Test: `GetAnswers_lists_each_event_type_once_in_the_order_they_were_added`.
- "Other" is left out of that list. A separate sentence says to choose it for any other event (Owner request). It shows only when a photographer offers "Other", and alone when that is the only event type. Tests: `GetAnswers_gives_other_apart_from_the_event_types`, `GetAnswers_gives_no_other_when_no_photographer_offers_it`, `GetAnswers_lists_no_event_types_when_other_is_the_only_one`, `Other_is_not_mentioned_when_no_photographer_offers_it`, `Only_other_is_mentioned_when_it_is_the_only_event_type`.
- "Other" is found by its stored name, set in `FaqService`, ignoring capitals and surrounding spaces. If it is renamed, it is listed like any other event type.
- Prices are in a table with a row for each event type and a column for each photographer, in the booking form's format. Tests: `Prices_are_in_a_table_with_a_header_for_each_photographer_and_event_type`, `Prices_look_the_same_whatever_the_servers_culture_is`.
- "Other" is the last row of the table, even when event types are added after it. Tests: `GetAnswers_lists_the_price_of_other_last_when_event_types_are_added_after_it`, `Other_is_the_last_row_of_the_price_table`.
- A cell is blank, with hidden text "No price listed", when the photographer doesn't offer the event type or has no price. Test: `GetAnswers_gives_no_price_when_an_event_type_is_not_offered_or_has_no_rate`.
- A table wider than the screen scrolls in its own box, also with the keyboard. Test, for the markup only: `Price_table_can_be_scrolled_with_the_keyboard_and_has_a_name`.
- Every photographer is named, even when two share a name. Test: `GetAnswers_names_every_photographer_even_when_two_have_the_same_name`.
- Locations are trimmed, listed once each, and blank ones skipped. Test: `GetAnswers_lists_each_location_once_and_skips_blank_ones`.
- A question with no data is left out. The booking question always shows. Tests: `Only_the_booking_question_is_asked_when_there_are_no_photographers`, `Prices_and_locations_are_not_asked_about_when_none_are_stored`, `Events_are_not_asked_about_when_no_event_types_are_stored`.
- Stored text is encoded. Test: `Answers_are_encoded_when_they_hold_html`.

## Known gaps

- The booking answer is fixed text in `Dashboard.cshtml`. Update it if the booking steps change. It mentions Book now under a photographer, which is missing when no photographer has a picture.
- The questions are not in the `Questions` table, and no page edits them.

## Data

Reads `Photographers`, `EventType` and `Rates` in one query.
