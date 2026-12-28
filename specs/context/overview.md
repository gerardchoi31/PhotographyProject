# Overview

A public-facing website for Bad Cousins Photography. It introduces the business, shows its photographers' pictures from SQL Server and takes bookings. Photographers can sign in to see their own bookings. The site writes to the database only when a booking is made on `/Book` or a password is changed on `/ChangePassword`; the `set-password` command also writes a password.

| Entry point | Result | Code |
|---|---|---|
| `/` | Logo, About us, photographers' pictures, each photographer with a Book now link | `src/BadCousins.Web/Pages/Dashboard.cshtml` |
| `/Book` | Booking form: photographer, up to three month calendars and times with taken ones crossed out, and customer details | `src/BadCousins.Web/Pages/Book.cshtml` |
| `/BookingConfirmed` | The booking just made, or a redirect to `/Book` | `src/BadCousins.Web/Pages/BookingConfirmed.cshtml` |
| `/SignIn` | Sign-in form for photographers | `src/BadCousins.Web/Pages/SignIn.cshtml` |
| `/ChangePassword` | Form for a signed-in photographer to choose a password | `src/BadCousins.Web/Pages/ChangePassword.cshtml` |
| `/Bookings` | The signed-in photographer's own bookings | `src/BadCousins.Web/Pages/Bookings.cshtml` |
| POST `/SignOut` | Signs out and redirects to `/` | `src/BadCousins.Web/Endpoints/AccountEndpoints.cs` |
| `set-password` command | Sets a photographer's temporary password from a terminal | `src/BadCousins.Web/Commands/SetPasswordCommand.cs` |
| `/Error` | Generic error message | `src/BadCousins.Web/Pages/Error.cshtml` |
| `/pictures/{id}` | Image bytes, or 404 | `src/BadCousins.Web/Endpoints/PictureEndpoints.cs` |

## Rules

- The dashboard is served at `/`, not `/Dashboard`, because `Dashboard.cshtml` declares `@page "/"`. Links use `asp-page="/Dashboard"`, which is the page name.
- The About us text is the owner's wording. Do not reword it without asking. (Owner request)
- `/Bookings` and `/ChangePassword` need a signed-in photographer. Every other route is public.
- Every page has a small sign-in link at the bottom, or a bar with the photographer's links when signed in. Both are in `_Layout.cshtml`.
- Unhandled errors go to `/Error` only outside Development. Set in `Program.cs`.

## Known gaps

- The site does not send emails about bookings or let anyone change them.
- No automated test covers the pages or routes.
