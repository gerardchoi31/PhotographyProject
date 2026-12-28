# Architecture

The project table and dependency direction are in `CLAUDE.md`. Clean architecture and SOLID are owner requirements. (Owner request)

## How a request moves

Dashboard, `/`:

1. `DashboardModel.OnGetAsync` calls `IGalleryService.GetPhotographersAsync`.
2. `GalleryService` adds the excluded photographer from `GalleryOptions` and calls `IPictureRepository.ListExceptPhotographerAsync`.
3. `PictureRepository` queries `PhotographyDbContext` and returns `GalleryPicture` records, which `GalleryService` groups into a `GalleryPhotographer` for each photographer.
4. `Dashboard.cshtml` renders a card for each photographer, with an `<img>` for each picture pointing to `/pictures/{id}` and a link to `/Book`.

Calendar, `/Book`:

1. `BookModel.OnGetAsync` reads `year`, `month`, `from`, `to` and `photographerId` from the query string and calls `IBookingCalendarService.GetCalendar`.
2. `BookingCalendarService` gets today from `TimeProvider` (the server's local date) and returns a `BookingCalendar`. It does not use the database.
3. `IBookingService.GetPhotographersAsync` lists the photographers, without the excluded one, through `IBookingRepository`. `BookModel` locks the page to the one in the query string if it is listed.
4. `IBookingAvailabilityService.GetAvailabilityAsync` loads the photographer's `TakenTime` records for all the months in one query, through `IBookingRepository`, and returns the fully booked dates and the state of each hour. The hourly times come from `IBookingTimeService`.
5. `Book.cshtml` renders one form with the selectors, a table for each month, the From and To hours and the customer fields.
6. When a photographer, date or time is picked, `wwwroot/js/booking.js` posts the choices to `?handler=Months` and replaces the calendars and hours with those in the response.

Booking, POST `/Book`:

1. `BookModel.OnPostAsync` uses the photographer in the address if they are listed, otherwise the one in the form, and passes a `BookingRequest` to `IBookingService.BookAsync`.
2. `BookingService` checks every field. With errors it returns them and saves nothing.
3. `BookingRepository.TryAddAsync` checks for an overlap and adds the customer and schedule in one serializable transaction, run through the EF Core execution strategy.
4. The page shows the errors with the availability loaded again, or redirects to `/BookingConfirmed`.

Sign-in, POST `/SignIn`:

1. `SignInModel.OnPostAsync` takes one attempt from the limiter in `SignInLimit`, then calls `IAccountService.SignInAsync`.
2. `AccountService` finds the photographer through `IAccountRepository` and checks the password with `IPasswordHasher`. It returns a `PhotographerSession`, or null.
3. The page stores the session in an encrypted cookie, using `PhotographerIdentity`.
4. On every later request that sends the cookie, `EndReplacedSessionAsync` calls `IAccountService.IsCurrentAsync`, which reads the photographer's row. The cookie is dropped if the password has changed.

Photographer's bookings, `/Bookings`:

1. Authorization sends signed-out visitors to `/SignIn`, and photographers with a temporary password to `/ChangePassword`.
2. `BookingsModel.OnGetAsync` takes the photographer ID from the signed-in identity and calls `IPhotographerBookingService`.
3. `PhotographerBookingService` gets today from `TimeProvider`, and `PhotographerBookingRepository` filters by photographer and date, or lists the cancelled ones.

Approving, POST `/Bookings?handler=Approve&id={id}`:

1. Authorization is the same as for `/Bookings`. `BookingsModel.OnPostApproveAsync` takes the photographer ID from the signed-in identity and calls `IPhotographerBookingService.ApproveAsync`.
2. `PhotographerBookingService` finds the photographer's booking and checks with `TimeProvider` that it has not started.
3. `PhotographerBookingRepository.ApproveAsync` sets `ApprovedAt` in one update that filters by schedule, photographer, not cancelled and not yet approved.
4. The page redirects to `/Bookings`, or returns 404.

Cancelling, POST `/CancelBooking/{id}`:

1. Authorization is the same as for `/Bookings`. `CancelBookingModel.OnPostAsync` takes the photographer ID from the signed-in identity and calls `IPhotographerBookingService.CancelAsync`.
2. `PhotographerBookingService` finds the photographer's booking and checks with `TimeProvider` that it has not started.
3. `PhotographerBookingRepository.CancelAsync` sets `CancelledAt` in one update that filters by schedule, photographer and not yet cancelled.
4. The page redirects to its own address, which shows the saved result, or returns 404.

Image, `/pictures/{id}`:

1. `PictureEndpoints` calls `IGalleryService.GetImageAsync`.
2. `GalleryService` gets the bytes from `IPictureRepository.FindImageDataAsync` and finds the type with `ImageContentType.Detect`.
3. The endpoint adds the cache headers and returns the file, or 404.

## Boundaries

- Application defines `IPictureRepository`, `IBookingRepository`, `IPhotographerBookingRepository`, `IAccountRepository` and `IPasswordHasher`; Infrastructure implements them. Application has no EF Core or ASP.NET Core reference.
- Infrastructure references the ASP.NET Core shared framework, only for the password hasher in `Security/PasswordHasher.cs`.
- `GalleryService`, `BookingCalendarService`, `BookingTimeService`, `BookingAvailabilityService`, `BookingService`, `PhotographerBookingService`, `AccountService`, `PictureRepository`, `BookingRepository`, `PhotographerBookingRepository`, `AccountRepository`, `PasswordHasher` and `PhotographyDbContext` are `internal`, so Web cannot use them directly. The compiler enforces this.
- `BadCousins.Application.csproj` exposes its internals to `BadCousins.Application.Tests`.
- No architecture test checks the project references.

## Where new code goes

| New code | Location |
|---|---|
| Entity | `src/BadCousins.Domain/Entities` |
| Use case, its interfaces and records | A feature folder in `src/BadCousins.Application`, like `Gallery` |
| Table mapping | `src/BadCousins.Infrastructure/Persistence/Configurations` (found automatically by `ApplyConfigurationsFromAssembly`) |
| Repository | `src/BadCousins.Infrastructure/Persistence`, registered in that project's `DependencyInjection.cs` |
| Page | `src/BadCousins.Web/Pages` |
| Script for a page | `src/BadCousins.Web/wwwroot/js`, loaded by that page; the page must work without it |
| Non-page route | `src/BadCousins.Web/Endpoints`, mapped in `Program.cs` |
| Sign-in cookie, policy and attempt limit | `src/BadCousins.Web/Authentication` |
| Terminal command | `src/BadCousins.Web/Commands`, run from `Program.cs` before the web server starts |

## Startup checks

- The app stops at startup if the `PhotographyProject` connection string is missing, or if `Gallery:ExcludedPhotographerId` is not above 0. Both are in `Program.cs`; neither is tested.
- SQL Server connections use EF Core's default retry policy, through `EnableRetryOnFailure` in Infrastructure's `DependencyInjection.cs`. A manual transaction must therefore run through the execution strategy, as in `BookingRepository`.
