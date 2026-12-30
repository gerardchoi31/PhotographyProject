# Photographer bookings

Photographers sign in to see their own bookings and those customers' contact details, and can approve or cancel a booking that has not started. The customer is emailed about either.

| Entry point | Result | Code |
|---|---|---|
| `/SignIn` | Sign-in form; redirects to `/Bookings` when already signed in | `src/BadCousins.Web/Pages/SignIn.cshtml` |
| `/ChangePassword` | Form to choose a new password | `src/BadCousins.Web/Pages/ChangePassword.cshtml` |
| `/Bookings` | Table of bookings from today onwards, those waiting for approval first, each with Approve and Cancel until it starts | `src/BadCousins.Web/Pages/Bookings.cshtml` |
| POST `/Bookings?handler=Approve&token={token}` | Approves the booking and redirects to `/Bookings` | `BookingsModel.OnPostApproveAsync` |
| `/Bookings?past=true` | The same table for bookings before today, latest first | `src/BadCousins.Web/Pages/Bookings.cshtml.cs` |
| `/Bookings?cancelled=true` | The same table for cancelled bookings of any date, last cancelled first | `src/BadCousins.Web/Pages/Bookings.cshtml.cs` |
| `/CancelBooking/{token}` | Asks for confirmation, or shows that the booking is cancelled or has started | `src/BadCousins.Web/Pages/CancelBooking.cshtml` |
| POST `/CancelBooking/{token}` | Cancels the booking and redirects to the same address | `CancelBookingModel.OnPostAsync` |
| POST `/SignOut` | Signs out and redirects to `/` | `src/BadCousins.Web/Endpoints/AccountEndpoints.cs` |
| `dotnet run --project src/BadCousins.Web -- set-password` | Sets or resets a temporary password | `src/BadCousins.Web/Commands/SetPasswordCommand.cs` |

## Rules

### Bookings

- Each photographer sees only their own bookings and those bookings' customers. No one sees everyone's (Owner request). The ID comes from the signed-in identity, never the address or a form. Tests: `GetUpcoming_asks_only_for_the_given_photographer_from_today`, `GetPast_asks_only_for_the_given_photographer_before_today`, `Photographer_sees_only_their_own_bookings`. The filter is in `PhotographerBookingRepository`; not tested.
- The photographer in `Gallery:ExcludedPhotographerId` can sign in and sees an empty list, because they cannot be booked (Owner request).
- Approve and Cancel addresses hold the booking ID as an encrypted token; see "IDs in addresses" in `architecture.md`. One that cannot be read gives the same 404 as a missing booking. Tests: `Approve_finds_nothing_when_the_token_is_bad`, `Cancel_finds_nothing_when_the_token_is_bad`.
- "Today" is the server's local date. A booking earlier today still counts as upcoming.
- Bookings are shown in a table (Owner request) with the columns When, Customer and Status. At normal text size it fits a 320 px screen, because long names and addresses wrap. When enlarged text makes it wider than the screen, it scrolls inside its own box, not the page, and the Status column stays in view. Tests: `Upcoming_bookings_are_a_table_with_those_waiting_for_approval_first`, `Other_bookings_are_a_table_with_nothing_to_approve_or_cancel`. The layout is not tested.
- The Customer cell has three layers in every view (Owner request): the name in bold, the event type with its price in smaller text, then, below a thin line, the email and phone in muted text. Each has a bold label, "Email:" or "Phone:" (Owner request), or the cell says "No email" or "No phone". They are text, not links. Test: `Customer_contact_details_are_labelled_or_said_to_be_missing`. How the layers look is not tested.
- Upcoming bookings that can still be approved come first (Owner request), then the rest: approved ones and ones that have started. Each group is by date, then start time, then ID. "Oldest" means the earliest booking date, because the database does not store when a booking was made. The rule is in `PhotographerBookingService`. Tests: `GetUpcoming_lists_bookings_waiting_for_approval_first_then_the_rest_earliest_first`, `GetUpcoming_lists_a_booking_with_the_rest_when_it_starts_at_this_moment`, `GetUpcoming_keeps_the_same_order_when_bookings_start_together`.
- Status says "Waiting for your approval" while a booking can be approved, and "Not approved" once it has started without approval. Tests: `Upcoming_bookings_are_a_table_with_those_waiting_for_approval_first`, `Other_bookings_are_a_table_with_nothing_to_approve_or_cancel`.
- Approve and Cancel in the table are buttons that are easy to click and tap (Owner request): Approve is filled and Cancel outlined, one above the other, equally wide and at least 2.75rem high. Cancel is still a link to the confirmation page. How they look is not tested.
- `/Bookings` and `/CancelBooking/{token}` are sent with `Cache-Control: no-store`. Not tested.

### Approving

- Photographers can approve a booking, beside Cancel (Owner request). Approving stores the time in `Schedules.ApprovedAt`. Test: `Approve_marks_the_booking_with_the_local_time_when_it_is_the_photographers_own`.
- Approve is one click with no confirmation page, because it frees and removes nothing. It needs a POST with the antiforgery token; a GET never approves. Test: `Approve_is_refused_when_the_antiforgery_token_is_missing`. The GET is not tested.
- An approved booking shows "Approved" and the date in place of the button, in the upcoming and past lists. Test: `Approve_marks_the_booking_and_emails_the_customer_when_it_is_the_photographers_own`. The past list is not tested.
- Someone else's booking and one that does not exist both give the same 404. Tests: `Approve_finds_nothing_when_the_booking_is_someone_elses_or_missing`, `Approve_finds_nothing_when_the_booking_is_another_photographers`. The update also filters by schedule and photographer ID; not tested.
- A booking that has started, even at this moment, or is cancelled cannot be approved. Tests: `Approve_changes_the_booking_only_when_it_has_not_started`, `Approve_changes_nothing_when_the_booking_is_cancelled`.
- Approving again changes nothing and keeps the first time. Test: `Approve_keeps_the_first_time_when_the_booking_is_already_approved`. For simultaneous requests, a single conditional update in `PhotographerBookingRepository` does this; not tested.
- An approved booking can still be cancelled until it starts, and then counts as cancelled. Test: `Cancel_marks_the_booking_when_it_is_approved`.
- Approval does not affect availability: a booking takes up its time whether or not it is approved.

### Cancelling

- Photographers can cancel a booking (Owner request). Test: `Cancel_marks_the_booking_with_the_local_time_when_it_is_the_photographers_own`.
- A cancelled booking is kept and marked with `Schedules.CancelledAt`, not deleted, and the customer record stays (Owner request).
- The cancelled time becomes free for other visitors (Owner request). The rule is `BookingOverlap.TakingUpTimeOf`; see `booking.md`.
- Cancelled bookings leave the upcoming and past lists. The photographer can still see them in the cancelled list (Owner request), which covers every date and shows the day each was cancelled. Test: `GetCancelled_lists_only_the_given_photographers_cancelled_bookings`. Leaving the other lists is a filter in `PhotographerBookingRepository`; not tested.
- The Cancel button only opens the confirmation, which shows the customer's name, date and times. Cancelling needs a POST with the antiforgery token. Tests: `Cancel_marks_the_booking_and_emails_the_customer_when_it_is_the_photographers_own`, `Cancel_is_refused_when_the_antiforgery_token_is_missing`.
- Someone else's booking and one that does not exist both give the same 404. Tests: `Cancel_finds_nothing_when_the_booking_is_someone_elses_or_missing`, `Cancel_finds_nothing_when_the_booking_is_another_photographers`. The update also filters by schedule and photographer ID; not tested.
- A booking that has started, even at this moment, cannot be cancelled. Test: `Cancel_changes_the_booking_only_when_it_has_not_started`.
- Cancelling again changes nothing and keeps the first time. Test: `Cancel_keeps_the_first_time_when_the_booking_is_already_cancelled`. For simultaneous requests, a single conditional update in `PhotographerBookingRepository` does this; not tested.
- Afterwards the page shows what happened to the email, with the customer's email and phone. The Web tests check only the message for an accepted email.

### Emails to customers

- The customer is emailed after their booking is approved and after it is cancelled (Owner request). Tests: `Approve_sends_one_approval_email_when_the_booking_changes`, `Cancel_sends_one_cancellation_email_when_the_booking_changes`.
- The approval email gives the reservation fee and, for each of the photographer's QR codes, the payment type and account name with the image shown below them, not as a file to open (Owner request). The fee is the same for every booking: `Booking:ReservationFee`, 500 pesos (Owner request). The home page gives it too; see `faq.md`. Tests: `Approve_sends_one_approval_email_when_the_booking_changes`, `Approve_shows_every_code_that_is_an_image`.
- An approval email with a QR code is sent as plain text and as HTML with the same wording, and email apps show the HTML when they can. Both say to turn on pictures or reply if a code is missing, because the plain text has no images. The images travel inside the email, not as links or `data:` addresses. How apps display it is not tested.
- Every line of the HTML is encoded, so a name cannot add HTML to an email. Test: `Approve_encodes_every_stored_value_in_the_html`.
- Without a QR code the approval email still gives the fee and says to reply to find out how to pay. A stored file that is not a JPEG, PNG, GIF or WebP image is left out with its account. Test: `Approve_says_to_ask_how_to_pay_when_there_is_no_usable_code`.
- An email is sent only after the update has succeeded, and only by the request that changed the booking. Tests: `Emails_are_sent_only_after_the_booking_has_changed`, `Repeating_a_change_sends_nothing_more`, `Nothing_is_sent_when_another_request_changes_the_booking_first`, `Nothing_is_sent_when_the_booking_has_started`, `Nothing_is_sent_when_the_booking_is_someone_elses_or_missing`.
- A failed email never undoes the change. Test: `Bookings_stay_changed_when_the_email_fails`. `SmtpEmailSender` gives up after 10 seconds and turns every failure into "not sent"; not tested.
- A browser that disconnects does not stop the email. Test: `Emails_are_still_sent_when_the_browser_disconnects_during_the_change`.
- Every other email is only plain text. Emails go to one address, with Reply-To set to the photographer. They give the date, times with the length, such as "2:00 PM to 4:00 PM (2 hours)" (Owner request), and the photographer's name, email and phone. The phone is left out when there is none. Test: `Emails_leave_out_the_phone_when_the_photographer_has_none`.
- A stored address that is not one plain address gets no email and counts as not sent. Tests: `Bookings_change_without_an_email_when_the_address_is_missing_or_invalid`, `IsValid_refuses_anything_else`.
- Line breaks in a name become spaces, so a customer cannot add lines to an email. No subject or header contains a customer's name. Test: `Emails_keep_a_name_on_one_line_when_it_contains_line_breaks`.
- The photographer is told once whether the mail server accepted the email, it was not sent, or there is no address. When `/CancelBooking/{token}` is opened later, it says it cannot tell. The Web tests check only the messages for an accepted email.
- The connection always uses TLS. A server without it gets no email. Not tested.
- A failure is logged without the address, the email's text or the password. Not tested.

#### Settings

`Email` section, class `EmailOptions`. Without `Host`, `UserName`, `Password` and `FromAddress` the site runs and sends nothing. With only some of them it does not start. `Port` defaults to 587 and `FromName` to "Bad Cousins Photography". Port 465 is not supported.

None of these may be committed. `CLAUDE.md` has the commands for setting them.

### Passwords

- Photographers sign in with their email in `Photographers` and a password (Owner request). Test: `SignIn_returns_the_photographer_when_the_password_is_right`.
- A command on the PC sets a temporary password, typed hidden, and also resets a forgotten one (Owner request). It asks twice and accepts no password as an argument.
- A temporary password must be changed before `/Bookings` opens (Owner request). Test: `Photographer_must_change_a_temporary_password_but_not_their_own`. The redirect is the `OwnPassword` policy. Test: `Temporary_password_must_be_changed_before_the_bookings_open`.
- No account can be created through the website (Owner request).
- A password has 12 to 128 characters and is not only spaces. There are no other composition rules. Tests: `Passwords_are_accepted_at_the_shortest_and_longest_lengths`, `ChangePassword_saves_nothing_when_an_entry_is_wrong`.
- A new password must differ from the current one, and changing it needs the current one. Test: `ChangePassword_saves_nothing_when_an_entry_is_wrong`.

### Sign-in

- An unknown email, no password set and a wrong password give the same message, and each checks one hash so they take about as long. Test: `SignIn_returns_null_after_one_password_check_when_the_details_are_wrong`.
- Each network address gets 10 attempts in 5 minutes, shared by sign-in and password changes and counting successful ones. Enforced in `SignInLimit`; not tested.
- A session lasts 8 hours and is not extended by use.
- Setting or changing a password ends the photographer's other sessions. Tests: `IsCurrent_is_false_for_other_sessions_when_the_password_changes`, `IsCurrent_is_false_when_the_same_password_is_set_again`, `Session_ends_when_the_password_is_reset`.
- After sign-in, only addresses on this site are followed. Tests: `SignIn_returns_to_the_page_with_a_token_that_needed_it`, `SignIn_opens_the_bookings_when_the_return_address_is_on_another_site`.

## Data

Reads `Photographers`, `Schedules`, `Customers` and `QRCodes`. `Photographers.Phone` is read only for emails. Writes only `Photographers.PasswordHash` and `MustChangePassword`, and `Schedules.CancelledAt` and `ApprovedAt` in the server's local time. Hashes come from ASP.NET Core Identity's `PasswordHasher` (PBKDF2, 210,000 iterations). The cookie holds the photographer's ID, name, whether the password must change, and a hash of the stored hash.

## Deliberate choices

- Attempts are limited by network address, not email, so nobody can lock a photographer out from elsewhere. Source: comment in `SignInLimit.cs`.
- The cookie is checked against the database on every request that sends it, so a reset takes effect at once. Source: comments in `PhotographerSession.cs` and `IAccountService.cs`.
- The pages read the saved booking after approving or cancelling, and TempData holds only the email's result under a key with the booking ID. The customer's details are in no cookie or address. Source: comments in `Bookings.cshtml.cs` and `CancelBooking.cshtml.cs`.

## Known gaps

- Guessing from many addresses is not limited, and restarting the site resets the count.
- Behind a reverse proxy, all visitors would share one limit until forwarded headers are configured.
- Signing out clears the browser's cookie. A copied cookie works until it expires or the password changes.
- Raising the iteration count does not upgrade stored hashes until the password is next set.
- Past and cancelled bookings have no paging.
- Cancelling cannot be undone on the site, and other details of a booking cannot be changed.
- Approving cannot be undone on the site.
- A failed email is not tried again, and delivery is not confirmed. An email that timed out can still arrive although the page says it was not sent.
- If the database connection drops just as a change is saved, the retry finds nothing to change and no email is sent.
- Whether an email was sent is not stored.
- Whether the reservation fee was paid is not recorded, and the email gives no date to pay it by.
- QR codes are added directly in the database; no page does it. Nothing checks that a code pays the account named beside it.
- No automated test covers signing out, the attempt limit, the length of a session, the command or `SmtpEmailSender`.

## Open questions

- Is 8 hours the right length for a session?
