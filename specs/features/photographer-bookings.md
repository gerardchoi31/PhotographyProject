# Photographer bookings

Photographers sign in to see their own bookings and those customers' contact details. The pages are read-only apart from changing a password.

| Entry point | Result | Code |
|---|---|---|
| `/SignIn` | Sign-in form; redirects to `/Bookings` when already signed in | `src/BadCousins.Web/Pages/SignIn.cshtml` |
| `/ChangePassword` | Form to choose a new password | `src/BadCousins.Web/Pages/ChangePassword.cshtml` |
| `/Bookings` | Bookings from today onwards, by date then time | `src/BadCousins.Web/Pages/Bookings.cshtml` |
| `/Bookings?past=true` | Bookings before today, latest first | `src/BadCousins.Web/Pages/Bookings.cshtml.cs` |
| POST `/SignOut` | Signs out and redirects to `/` | `src/BadCousins.Web/Endpoints/AccountEndpoints.cs` |
| `dotnet run --project src/BadCousins.Web -- set-password` | Sets or resets a temporary password | `src/BadCousins.Web/Commands/SetPasswordCommand.cs` |

## Rules

### Bookings

- Each photographer sees only their own bookings and those bookings' customers. No one sees everyone's (Owner request). The ID comes from the signed-in identity, never the address or a form. Tests: `GetUpcoming_asks_only_for_the_given_photographer_from_today`, `GetPast_asks_only_for_the_given_photographer_before_today`. The filter is in `PhotographerBookingRepository`; not tested.
- The photographer in `Gallery:ExcludedPhotographerId` can sign in and sees an empty list, because they cannot be booked (Owner request).
- "Today" is the server's local date. A booking earlier today still counts as upcoming.
- The page is sent with `Cache-Control: no-store`. Not tested.

### Passwords

- Photographers sign in with their email in `Photographers` and a password (Owner request). Test: `SignIn_returns_the_photographer_when_the_password_is_right`.
- A command on the PC sets a temporary password, typed hidden, and also resets a forgotten one (Owner request). It asks twice and accepts no password as an argument.
- A temporary password must be changed before `/Bookings` opens (Owner request). Test: `Photographer_must_change_a_temporary_password_but_not_their_own`. The redirect is the `OwnPassword` policy; not tested.
- No account can be created through the website (Owner request).
- A password has 12 to 128 characters and is not only spaces. There are no other composition rules. Tests: `Passwords_are_accepted_at_the_shortest_and_longest_lengths`, `ChangePassword_saves_nothing_when_an_entry_is_wrong`.
- A new password must differ from the current one, and changing it needs the current one. Test: `ChangePassword_saves_nothing_when_an_entry_is_wrong`.

### Sign-in

- An unknown email, no password set and a wrong password give the same message, and each checks one hash so they take about as long. Test: `SignIn_returns_null_after_one_password_check_when_the_details_are_wrong`.
- Each network address gets 10 attempts in 5 minutes, shared by sign-in and password changes and counting successful ones. Enforced in `SignInLimit`; not tested.
- A session lasts 8 hours and is not extended by use.
- Setting or changing a password ends the photographer's other sessions. Tests: `IsCurrent_is_false_for_other_sessions_when_the_password_changes`, `IsCurrent_is_false_when_the_same_password_is_set_again`.
- After sign-in, only addresses on this site are followed. Not tested.

## Data

Reads `Photographers`, `Schedules` and `Customers`. Writes only `Photographers.PasswordHash` and `MustChangePassword`. Hashes come from ASP.NET Core Identity's `PasswordHasher` (PBKDF2, 210,000 iterations). The cookie holds the photographer's ID, name, whether the password must change, and a hash of the stored hash.

## Deliberate choices

- Attempts are limited by network address, not email, so nobody can lock a photographer out from elsewhere. Source: comment in `SignInLimit.cs`.
- The cookie is checked against the database on every request that sends it, so a reset takes effect at once. Source: comments in `PhotographerSession.cs` and `IAccountService.cs`.

## Known gaps

- Guessing from many addresses is not limited, and restarting the site resets the count.
- Behind a reverse proxy, all visitors would share one limit until forwarded headers are configured.
- Signing out clears the browser's cookie. A copied cookie works until it expires or the password changes.
- Raising the iteration count does not upgrade stored hashes until the password is next set.
- Past bookings have no paging.
- Bookings cannot be changed or cancelled on the site.
- No automated test covers the pages, the cookie, the limit or the command.

## Open questions

- Is 8 hours the right length for a session?
