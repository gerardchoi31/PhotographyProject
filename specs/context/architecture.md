# Architecture

The project table and dependency direction are in `CLAUDE.md`. Clean architecture and SOLID are owner requirements. (Owner request)

## How a request moves

Dashboard, `/`:

1. `DashboardModel.OnGetAsync` calls `IGalleryService.GetPhotographersAsync`.
2. `GalleryService` adds the excluded photographer from `GalleryOptions` and calls `IPictureRepository.ListExceptPhotographerAsync`.
3. `PictureRepository` queries `PhotographyDbContext` and returns `GalleryPicture` records, which `GalleryService` groups into a `GalleryPhotographer` for each photographer.
4. `Dashboard.cshtml` renders a card for each photographer, with an `<img>` for each picture pointing to `/pictures/{id}` and a link to `/Book`.

Calendar, `/Book`:

1. `BookModel.OnGetAsync` reads `year`, `month`, `from`, `to` and `photographerId` from the query string and calls `IBookingCalendarService.GetCalendar` and `IBookingTimeService.GetTimes`.
2. `BookingCalendarService` gets today from `TimeProvider` (the server's local date) and returns a `BookingCalendar`. `BookingTimeService` returns the hourly times. Neither uses the database.
3. `IBookingService.GetPhotographersAsync` lists the photographers, without the excluded one, through `IBookingRepository`. `BookModel` locks the page to the one in the query string if it is listed.
4. `Book.cshtml` renders one form with the selectors, a table for each month and the customer fields.

Booking, POST `/Book`:

1. `BookModel.OnPostAsync` uses the photographer in the address if they are listed, otherwise the one in the form, and passes a `BookingRequest` to `IBookingService.BookAsync`.
2. `BookingService` checks every field. With errors it returns them and saves nothing.
3. `BookingRepository.TryAddAsync` checks for an overlap and adds the customer and schedule in one serializable transaction, run through the EF Core execution strategy.
4. The page shows the errors, or redirects to `/BookingConfirmed`.

Image, `/pictures/{id}`:

1. `PictureEndpoints` calls `IGalleryService.GetImageAsync`.
2. `GalleryService` gets the bytes from `IPictureRepository.FindImageDataAsync` and finds the type with `ImageContentType.Detect`.
3. The endpoint adds the cache headers and returns the file, or 404.

## Boundaries

- Application defines `IPictureRepository` and `IBookingRepository`; Infrastructure implements them. Application has no EF Core or ASP.NET Core reference.
- `GalleryService`, `BookingCalendarService`, `BookingTimeService`, `BookingService`, `PictureRepository`, `BookingRepository` and `PhotographyDbContext` are `internal`, so Web cannot use them directly. The compiler enforces this.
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
| Non-page route | `src/BadCousins.Web/Endpoints`, mapped in `Program.cs` |

## Startup checks

- The app stops at startup if the `PhotographyProject` connection string is missing, or if `Gallery:ExcludedPhotographerId` is not above 0. Both are in `Program.cs`; neither is tested.
- SQL Server connections use EF Core's default retry policy, through `EnableRetryOnFailure` in Infrastructure's `DependencyInjection.cs`. A manual transaction must therefore run through the execution strategy, as in `BookingRepository`.
