# Frequently asked questions

The last section of the home page, headed "FAQ" (Owner request). Six questions, closed at first (Owner request). The reservation fee is answered from the settings and how to book with fixed text; the others from the database (Owner request).

| Entry point | Result | Code |
|---|---|---|
| `/` | The questions section | `src/BadCousins.Web/Pages/Dashboard.cshtml` |

## Rules

- The questions, in order: events, prices, reservation fee, photographers, locations, how to book. They use `<details>`, so they need no script. Test: `Questions_come_last_on_the_page_and_start_closed`.
- Answers cover every photographer who can be booked, with or without a picture. The one in `Gallery:ExcludedPhotographerId` is left out (Owner request). Tests: `GetAnswers_excludes_the_configured_photographer`, `Answers_come_from_every_photographer_except_the_excluded_one`. The filter is in `FaqRepository`; not tested.
- Event types are listed once each, in the order they were added. Capitals and surrounding spaces are ignored. Test: `GetAnswers_lists_each_event_type_once_in_the_order_they_were_added`.
- "Other" is left out of that list. A separate sentence says to choose it for any other event (Owner request). It shows only when a photographer offers "Other", and alone when that is the only event type. Tests: `GetAnswers_gives_other_apart_from_the_event_types`, `GetAnswers_gives_no_other_when_no_photographer_offers_it`, `GetAnswers_lists_no_event_types_when_other_is_the_only_one`, `Other_is_not_mentioned_when_no_photographer_offers_it`, `Only_other_is_mentioned_when_it_is_the_only_event_type`.
- "Other" is found by its stored name, set in `FaqService`, ignoring capitals and surrounding spaces. If it is renamed, it is listed like any other event type.
- Prices are in a table with a row for each event type and a column for each photographer, in the booking form's format. Tests: `Prices_are_in_a_table_with_a_header_for_each_photographer_and_event_type`, `Prices_look_the_same_whatever_the_servers_culture_is`.
- Each cell also has how long the photographer's event lasts, from `EventType.Hours`, on its own line below the price (Owner request). It is in the cell because the same event can have a different length for each photographer. The words come from `BookingLength`. Tests: `GetAnswers_gives_each_photographers_own_length_for_each_event_type`, `Prices_are_in_a_table_with_a_header_for_each_photographer_and_event_type`.
- "Other" is the last row of the table, even when event types are added after it. Tests: `GetAnswers_lists_the_price_of_other_last_when_event_types_are_added_after_it`, `Other_is_the_last_row_of_the_price_table`.
- A cell has the hidden text "No price listed" when the photographer doesn't offer the event type or has no price for it. It is otherwise blank when they don't offer it, and shows only the length when they have no price. Tests: `GetAnswers_gives_no_price_when_an_event_type_is_not_offered_or_has_no_rate`, `GetAnswers_gives_the_length_when_an_event_type_is_offered_without_a_price`, `Length_is_shown_when_an_event_type_is_offered_without_a_price`.
- The table, with its question, shows only when at least one price is stored. Test: `GetAnswers_lists_no_prices_when_no_event_type_has_one`.
- "Is there a reservation fee?" is answered "Yes, ₱500." (Owner request). The amount is `Booking:ReservationFee`, as in the approval email, in the same format as the prices. Tests: `GetAnswers_gives_the_reservation_fee_from_the_settings_when_there_are_no_photographers`, `Reservation_fee_comes_from_the_settings`.
- A table wider than the screen scrolls in its own box, also with the keyboard. Test, for the markup only: `Price_table_can_be_scrolled_with_the_keyboard_and_has_a_name`.
- Every photographer is named, even when two share a name. Test: `GetAnswers_names_every_photographer_even_when_two_have_the_same_name`.
- Locations are trimmed, listed once each, and blank ones skipped. Test: `GetAnswers_lists_each_location_once_and_skips_blank_ones`.
- A question with no data is left out. The reservation fee and booking questions always show. Tests: `Only_the_fee_and_booking_questions_are_asked_when_there_are_no_photographers`, `Prices_and_locations_are_not_asked_about_when_none_are_stored`, `Events_are_not_asked_about_when_no_event_types_are_stored`.
- Stored text is encoded. Test: `Answers_are_encoded_when_they_hold_html`.

## Known gaps

- The booking answer is fixed text in `Dashboard.cshtml`. Update it if the booking steps change. It mentions Book now under a photographer, which is missing when no photographer has a picture.
- The questions are not in the `Questions` table, and no page edits them.

## Data

Reads `Photographers`, `EventType` and `Rates` in one query, and `Booking:ReservationFee` from the settings.
