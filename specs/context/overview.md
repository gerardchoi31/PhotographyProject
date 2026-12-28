# Overview

A public-facing website for Bad Cousins Photography. It introduces the business, shows its photographers' pictures from SQL Server and takes bookings. Only the booking form on `/Book` writes to the database.

| Entry point | Result | Code |
|---|---|---|
| `/` | Logo, About us, photographers' pictures, each photographer with a Book now link | `src/BadCousins.Web/Pages/Dashboard.cshtml` |
| `/Book` | Booking form: up to three month calendars, times, photographer and customer details | `src/BadCousins.Web/Pages/Book.cshtml` |
| `/BookingConfirmed` | The booking just made, or a redirect to `/Book` | `src/BadCousins.Web/Pages/BookingConfirmed.cshtml` |
| `/Error` | Generic error message | `src/BadCousins.Web/Pages/Error.cshtml` |
| `/pictures/{id}` | Image bytes, or 404 | `src/BadCousins.Web/Endpoints/PictureEndpoints.cs` |

## Rules

- The dashboard is served at `/`, not `/Dashboard`, because `Dashboard.cshtml` declares `@page "/"`. Links use `asp-page="/Dashboard"`, which is the page name.
- The About us text is the owner's wording. Do not reword it without asking. (Owner request)
- Unhandled errors go to `/Error` only outside Development. Set in `Program.cs`.

## Known gaps

- Bookings are saved, but the site does not show them, send emails about them or let anyone change them.
- There is no sign-in or permission check; every route is public. `Program.cs` registers no authentication.
- No automated test covers the pages or routes.
