# Overview

A public-facing website for Bad Cousins Photography. It introduces the business and shows its photographers' pictures from SQL Server. The site only reads data: no page or endpoint writes to the database.

| Entry point | Result | Code |
|---|---|---|
| `/` | Logo, About us, pictures, Book now link | `src/BadCousins.Web/Pages/Dashboard.cshtml` |
| `/Book` | Up to three month calendars with month, year, from-time and to-time selectors; nothing can be booked | `src/BadCousins.Web/Pages/Book.cshtml` |
| `/Error` | Generic error message | `src/BadCousins.Web/Pages/Error.cshtml` |
| `/pictures/{id}` | Image bytes, or 404 | `src/BadCousins.Web/Endpoints/PictureEndpoints.cs` |

## Rules

- The dashboard is served at `/`, not `/Dashboard`, because `Dashboard.cshtml` declares `@page "/"`. Links use `asp-page="/Dashboard"`, which is the page name.
- The About us text is the owner's wording. Do not reword it without asking. (Owner request)
- Unhandled errors go to `/Error` only outside Development. Set in `Program.cs`.

## Known gaps

- Booking submission is not built. The owner chose to leave it for later. (Owner request) `/Book` shows a calendar and keeps the chosen times in the URL only: it does not show availability, take a date or customer details, or read or write the database. The page says online booking is not open yet.
- There is no sign-in or permission check; every route is public. `Program.cs` registers no authentication.
- No automated test covers the pages or routes.
