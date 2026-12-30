# Overview

A public-facing website for Bad Cousins Photography. It introduces the business, shows its photographers' pictures from SQL Server and takes bookings. Photographers can sign in to see, approve and cancel their own bookings. The photographer and the customer are emailed when a booking is made, and the customer again when it is approved or cancelled, if the `Email` settings are filled in. The site writes to the database only when a booking is made on `/Book`, a booking is approved on `/Bookings`, a booking is cancelled on `/CancelBooking/{token}` or a password is changed on `/ChangePassword`; the `set-password` command also writes a password.

| Entry point | Result | Code |
|---|---|---|
| `/` | Logo, About us, photographers' pictures, each photographer with a Book now link, frequently asked questions | `src/BadCousins.Web/Pages/Dashboard.cshtml` |
| `/Book` | Booking form: photographer, event type with its price and length, up to two month calendars and start times with taken ones crossed out, and a popup for customer details | `src/BadCousins.Web/Pages/Book.cshtml` |
| `/BookingConfirmed` | The booking just made, or a redirect to `/Book` | `src/BadCousins.Web/Pages/BookingConfirmed.cshtml` |
| `/SignIn` | Sign-in form for photographers | `src/BadCousins.Web/Pages/SignIn.cshtml` |
| `/ChangePassword` | Form for a signed-in photographer to choose a password | `src/BadCousins.Web/Pages/ChangePassword.cshtml` |
| `/Bookings` | The signed-in photographer's own bookings in a table, those waiting for approval first, which they can approve there | `src/BadCousins.Web/Pages/Bookings.cshtml` |
| `/CancelBooking/{token}` | Confirmation for cancelling one of the photographer's own bookings, then the result | `src/BadCousins.Web/Pages/CancelBooking.cshtml` |
| POST `/SignOut` | Signs out and redirects to `/` | `src/BadCousins.Web/Endpoints/AccountEndpoints.cs` |
| `set-password` command | Sets a photographer's temporary password from a terminal | `src/BadCousins.Web/Commands/SetPasswordCommand.cs` |
| `/Error` | Generic error message | `src/BadCousins.Web/Pages/Error.cshtml` |
| `/pictures/{token}` | Image bytes, or 404 | `src/BadCousins.Web/Endpoints/PictureEndpoints.cs` |

## Rules

- The dashboard is served at `/`, not `/Dashboard`, because `Dashboard.cshtml` declares `@page "/"`. Links use `asp-page="/Dashboard"`, which is the page name.
- The About us text is the owner's wording. Do not reword it without asking. (Owner request)
- `/Bookings`, `/CancelBooking/{token}` and `/ChangePassword` need a signed-in photographer. Every other route is public.
- Every page has a small sign-in link at the bottom, or a bar with the photographer's links when signed in. Both are in `_Layout.cshtml`.
- Every screen has the same layout, made for phones first: one column, centred and at most 36rem wide (Owner request). It replaces the separate wide layout that fitted a PC window without scrolling. `site.css` has no rules for particular screen sizes; do not add any.
- Buttons, links, fields and questions are at least 2.75rem (44 px) high, and dates about that. Pages do not scroll sideways from 320 px wide; a price or bookings table that is too wide scrolls inside its own box. Not tested automatically.
- The home and booking pages have a description, an address for search engines and a preview for shared links, with the logo as the picture. A page gets them by setting `Description` and `Address` in `ViewData`; every other page asks search engines not to list it. The code is `_LinkPreview.cshtml`. Tests: `LinkPreviewTests`.
- A shared booking link names the photographer and stays locked to them, while search engines are given `/Book` alone, because the token differs on every visit. Test: `Shared_booking_link_names_the_photographer_and_stays_locked_to_them`.
- The addresses in a preview come from the request. Behind a reverse proxy they would be wrong until forwarded headers are configured.
- Addresses hold encrypted tokens instead of database IDs (Owner request). See "IDs in addresses" in `architecture.md`.
- Unhandled errors go to `/Error` only outside Development. Set in `Program.cs`.

## Known gaps

- Bookings can be approved or cancelled, but not changed.
- Automated tests cover only part of the pages and routes; see "Automated tests" in `architecture.md`.
