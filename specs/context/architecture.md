# Architecture

The project table and dependency direction are in `CLAUDE.md`. Clean architecture and SOLID are owner requirements. (Owner request)

## How a request moves

Dashboard, `/`:

1. `DashboardModel.OnGetAsync` calls `IGalleryService.GetPicturesAsync`.
2. `GalleryService` adds the excluded photographer from `GalleryOptions` and calls `IPictureRepository.ListExceptPhotographerAsync`.
3. `PictureRepository` queries `PhotographyDbContext` and returns `GalleryPicture` records.
4. `Dashboard.cshtml` renders an `<img>` for each one, pointing to `/pictures/{id}`.

Calendar, `/Book`:

1. `BookModel.OnGet` reads `year`, `month`, `from` and `to` from the query string and calls `IBookingCalendarService.GetCalendar` and `IBookingTimeService.GetTimes`.
2. `BookingCalendarService` gets today from `TimeProvider` (the server's local date) and returns a `BookingCalendar`. `BookingTimeService` returns the hourly times. Neither uses the database.
3. `Book.cshtml` renders the selectors and one table for each month.

Image, `/pictures/{id}`:

1. `PictureEndpoints` calls `IGalleryService.GetImageAsync`.
2. `GalleryService` gets the bytes from `IPictureRepository.FindImageDataAsync` and finds the type with `ImageContentType.Detect`.
3. The endpoint adds the cache headers and returns the file, or 404.

## Boundaries

- Application defines `IPictureRepository`; Infrastructure implements it. Application has no EF Core or ASP.NET Core reference.
- `GalleryService`, `BookingCalendarService`, `BookingTimeService`, `PictureRepository` and `PhotographyDbContext` are `internal`, so Web cannot use them directly. The compiler enforces this.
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
- SQL Server connections use EF Core's default retry policy, through `EnableRetryOnFailure` in Infrastructure's `DependencyInjection.cs`.
