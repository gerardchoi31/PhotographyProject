# Architecture

The project table and dependency direction are in `CLAUDE.md`. Clean architecture and SOLID are owner requirements. (Owner request)

## How a request moves

Dashboard, `/`:

1. `DashboardModel.OnGetAsync` calls `IGalleryService.GetPhotographersAsync`.
2. `GalleryService` adds the excluded photographer from `GalleryOptions` and calls `IPictureRepository.ListExceptPhotographerAsync`.
3. `PictureRepository` queries `PhotographyDbContext` and returns `GalleryPicture` records, which `GalleryService` groups into a `GalleryPhotographer` for each photographer.
4. `Dashboard.cshtml` renders a card for each photographer, with an `<img>` for each picture pointing to `/pictures/{token}` and a link to `/Book`. `LinkTokens` makes the tokens.
5. `DashboardModel` then calls `IFaqService.GetAnswersAsync`. `FaqService` adds the same excluded photographer, gets the others with their locations, event types, prices and hours in one query through `IFaqRepository`, adds the reservation fee from `BookingOptions`, and returns `FaqAnswers`. `Dashboard.cshtml` leaves out each question with no data.

Calendar, `/Book`:

1. `BookModel.OnGetAsync` reads `year`, `month`, `from` and `photographerId` from the query string and calls `IBookingCalendarService.GetCalendar`.
2. `BookingCalendarService` gets today from `TimeProvider` (the server's local date) and returns a `BookingCalendar`. It does not use the database.
3. `IBookingService.GetPhotographersAsync` lists the photographers, without the excluded one, through `IBookingRepository`. `BookModel` reads the token in the query string with `LinkTokens` and locks the page to that photographer if they are listed.
4. `IBookingService.GetEventTypesAsync` lists the chosen photographer's event types with their prices and hours, through `IBookingRepository`.
5. `IBookingAvailabilityService.GetAvailabilityAsync` loads the photographer's `TakenTime` records for all the months in one query, through `IBookingRepository`, and returns the fully booked dates and the state of each start hour, for the length of the chosen event type. The hourly times and the end of a booking come from `IBookingTimeService`.
6. `Book.cshtml` renders one form with the selectors, including the event types, a table for each month, the start times and a `<dialog>` with the customer fields.
7. When a photographer, event type, date or time is picked, `wwwroot/js/booking.js` posts the choices to `?handler=Months` and replaces the calendars, hours and event types with those in the response. It also opens the dialog when Book is pressed.

Booking, POST `/Book`:

1. `BookModel.OnPostAsync` uses the photographer from the token in the address if they are listed, otherwise the one in the form, and passes a `BookingRequest` to `IBookingService.BookAsync`.
2. `BookingRequestChecker` checks every field, takes the event type's name, price and hours from the database, and works out the end. With errors `BookingService` returns them and saves nothing.
3. `BookingRepository.TryAddAsync` checks for an overlap, or less than an hour of rest, with `BookingOverlap` and adds the customer and schedule in one serializable transaction, run through the EF Core execution strategy.
4. The page shows the errors with the availability loaded again, or redirects to `/BookingConfirmed`.

Sign-in, POST `/SignIn`:

1. `SignInModel.OnPostAsync` takes one attempt from the limiter in `SignInLimit`, then calls `IAccountService.SignInAsync`.
2. `AccountService` finds the photographer through `IAccountRepository` and checks the password with `IPasswordHasher`. It returns a `PhotographerSession`, or null.
3. The page stores the session in an encrypted cookie, using `PhotographerIdentity`.
4. On every later request that sends the cookie, `EndReplacedSessionAsync` calls `IAccountService.IsCurrentAsync`, which reads the photographer's row. The cookie is dropped if the password has changed.

Photographer's bookings, `/Bookings`:

1. Authorization sends signed-out visitors to `/SignIn`, and photographers with a temporary password to `/ChangePassword`.
2. `BookingsModel.OnGetAsync` takes the photographer ID from the signed-in identity and calls `IPhotographerBookingService`.
3. `PhotographerBookingService` gets today from `TimeProvider`, and `PhotographerBookingRepository` filters by photographer and date, or lists the cancelled ones. The service then puts the upcoming bookings that can still be approved first (Owner request).

Approving, POST `/Bookings?handler=Approve&token={token}`:

1. Authorization is the same as for `/Bookings`. `BookingsModel.OnPostApproveAsync` reads the booking ID from the token, or returns 404, takes the photographer ID from the signed-in identity and calls `IPhotographerBookingService.ApproveAsync`.
2. `PhotographerBookingService` finds the photographer's booking and checks with `TimeProvider` that it has not started.
3. `PhotographerBookingRepository.ApproveAsync` sets `ApprovedAt` in one update that filters by schedule, photographer, not cancelled and not yet approved, and reports whether a row changed.
4. If it did, `BookingEmail` writes the email, with the reservation fee and the photographer's QR codes, which were read before the update. With a code, `BookingEmailHtml` also writes an HTML version that shows the images (Owner request). Then `IEmailSender` sends it. The browser disconnecting stops neither the update nor the email.
5. The page keeps the `BookingEmailResult` in TempData and redirects to `/Bookings`, which shows it, or returns 404.

Cancelling, POST `/CancelBooking/{token}`:

1. Authorization is the same as for `/Bookings`. `CancelBookingModel.OnPostAsync` reads the booking ID from the token, or returns 404, takes the photographer ID from the signed-in identity and calls `IPhotographerBookingService.CancelAsync`.
2. `PhotographerBookingService` finds the photographer's booking and checks with `TimeProvider` that it has not started.
3. `PhotographerBookingRepository.CancelAsync` sets `CancelledAt` in one update that filters by schedule, photographer and not yet cancelled, and reports whether a row changed.
4. The email is sent as for approving.
5. The page keeps the `BookingEmailResult` in TempData and redirects to its own address, which shows the saved booking and that result, or returns 404.

Image, `/pictures/{token}`:

1. `PictureEndpoints` reads the picture ID from the token, or returns 404, and calls `IGalleryService.GetImageAsync`.
2. `GalleryService` gets the bytes from `IPictureRepository.FindImageDataAsync` and finds the type with `ImageContentType.Detect`.
3. The endpoint adds the cache headers and returns the file, or 404.

## IDs in addresses

Picture, photographer and booking IDs appear in addresses only as encrypted tokens, so visitors cannot read, guess or change them (Owner request). `LinkTokens` in `src/BadCousins.Web/Links` makes and reads them with ASP.NET Core Data Protection. Application uses plain IDs. Test: `LinkTokensTests`. Where the keys are stored is not tested, because the tests keep theirs in memory.

- An altered token, a plain number and a token of another kind are refused without an error. `LinkKind` lists the kinds. Pictures and bookings give 404; `/Book` shows its notice and the selector. Tests: `Picture_is_not_found_when_the_token_is_bad`, `Approve_finds_nothing_when_the_token_is_bad`, `Cancel_finds_nothing_when_the_token_is_bad`, `Photographer_is_not_locked_when_the_token_is_bad`.
- A token hides an ID but gives no permission: anyone with the link can use it. Every other check stays, such as filtering bookings by the signed-in photographer. Tests: `Booking_is_unchanged_when_signed_out`, `Cancel_finds_nothing_when_the_booking_is_another_photographers`.
- An ID keeps its token while the site runs, so browsers can reuse the pictures they hold. After a restart, pictures get new addresses and are downloaded once more.
- Tokens do not expire. One from before a restart still works, as long as its key is available. Test: `Read_accepts_a_token_from_before_a_restart_only_when_the_keys_are_the_same`.
- The Photographer selector on `/Book` posts plain IDs in the form, not in the address.

The keys are the ones that already protect the sign-in cookie, TempData and forms. Nothing configures their storage, so the defaults apply. On the development PC they are in `%LOCALAPPDATA%\ASP.NET\DataProtection-Keys`, encrypted for that Windows account. New keys are added over time and old ones are kept, so old links keep working.

Old links stop working if the keys are deleted, or if the site moves to another computer, Windows account or folder; the folder path is part of the encryption by default. A shared Book now link then shows the notice and the selector. Before hosting the site, choose a lasting, protected place for the keys, outside the repository, and set a fixed application name.

## Language and formats

The site is in English whatever the server's culture is. `Program.cs` gives every request the invariant culture through `UseRequestLocalization`, so forms are read and pages formatted the same way everywhere. It has no culture providers, so a visitor's browser, address or cookie cannot change that. Test: `CultureTests`, which covers the browser but not the address or cookie.

- This covers requests only. The `set-password` command and code that runs outside a request use the server's culture.
- Text that Application writes, such as emails, names its culture itself, because Application cannot rely on Web.

## Boundaries

- Application defines `IPictureRepository`, `IBookingRepository`, `IPhotographerBookingRepository`, `IPhotographerContactRepository`, `IPaymentCodeRepository`, `IFaqRepository`, `IAccountRepository`, `IPasswordHasher` and `IEmailSender`; Infrastructure implements them. Application has no EF Core or ASP.NET Core reference.
- Infrastructure references the ASP.NET Core shared framework, for the password hasher in `Security/PasswordHasher.cs` and for logging in `Emails/SmtpEmailSender.cs`.
- `GalleryService`, `BookingCalendarService`, `BookingTimeService`, `BookingAvailabilityService`, `BookingService`, `BookingCatalog`, `BookingRequestChecker`, `NewBookingNotifier`, `PhotographerBookingService`, `FaqService`, `AccountService`, `PictureRepository`, `BookingRepository`, `PhotographerBookingRepository`, `PhotographerContactRepository`, `PaymentCodeRepository`, `FaqRepository`, `AccountRepository`, `PasswordHasher`, `SmtpEmailSender` and `PhotographyDbContext` are `internal`, so Web cannot use them directly. The compiler enforces this.
- `BadCousins.Application.csproj` exposes its internals to `BadCousins.Application.Tests`.
- No architecture test checks the project references.

## Where new code goes

| New code | Location |
|---|---|
| Entity | `src/BadCousins.Domain/Entities` |
| Use case, its interfaces and records | A feature folder in `src/BadCousins.Application`, like `Gallery` |
| Table mapping | `src/BadCousins.Infrastructure/Persistence/Configurations` (found automatically by `ApplyConfigurationsFromAssembly`) |
| Repository | `src/BadCousins.Infrastructure/Persistence`, registered in that project's `DependencyInjection.cs` |
| Email sending | `src/BadCousins.Infrastructure/Emails`; the text and HTML of an email belong to its feature in Application |
| Page | `src/BadCousins.Web/Pages` |
| Text format shared by pages | `src/BadCousins.Web/Display` |
| Text format of a price or event type, shared by pages and emails | `Price` and `EventTypeText` in `src/BadCousins.Application/Booking` |
| Length of a booking, in hours and in words | `BookingLength` in `src/BadCousins.Application/Booking` |
| Script for a page | `src/BadCousins.Web/wwwroot/js`, loaded by that page; the page must work without it |
| Non-page route | `src/BadCousins.Web/Endpoints`, mapped in `Program.cs` |
| Another kind of ID in an address | `LinkKind` in `src/BadCousins.Web/Links` |
| Sign-in cookie, policy and attempt limit | `src/BadCousins.Web/Authentication` |
| Limit on bookings by network address | `src/BadCousins.Web/Limits` |
| Terminal command | `src/BadCousins.Web/Commands`, run from `Program.cs` before the web server starts |

## Automated tests

- `BadCousins.Application.Tests` tests the services with fake repositories. `BadCousins.Web.Tests` runs the real site in memory and uses it through HTTP, including the sign-in form, cookies and antiforgery tokens.
- `TestSite` in the Web tests removes every service that Infrastructure registers, except the password hasher, and adds the ones in `Fakes`. A new repository or sender needs a fake there: without one, the site does not start and the tests fail.
- The Web tests cannot reach the real database, email settings or encryption keys. They use their own environment instead of Development, a connection string SQL Server's client refuses, and keys in memory. Test: `TestSiteTests`.
- `BadCousins.Infrastructure.Tests` runs the repositories on SQL Server, in a temporary database made from `create_tables.sql` and dropped afterwards. It uses the local default instance, or the connection string in `BADCOUSINS_TEST_SERVER`.
- The database tests can create and drop only databases named `BadCousinsTests_` and 32 hexadecimal characters. The script is not run if it still names a real database or has the word USE after its first batch. Tests: `TestDatabaseTests`, `TestDatabaseNameTests`, `SchemaScriptTests`, `TestServerTests`.
- The `tester` agent tries flows that save data on a copy of the site, run by `.claude/skills/tester-testing-on-a-temporary-database/temporary-site.ps1`. It uses a temporary database with the same kind of name on the local default instance, an environment other than Development, and no email. The script adds made-up rows, so a change to the tables or to the password hash's format may need a change there too.
- A new table must be added to `TestDatabase.EmptyAsync`. Test: `Empty_removes_the_rows_of_every_table`.
- Nothing tests `SmtpEmailSender`, `wwwroot/js/booking.js` or the styles.
- `.github/workflows/tests.yml` builds the solution and runs all the tests on Ubuntu, for every pull request and every push to `main`. It has read-only access and uses no secrets. It starts SQL Server in a container for the database tests, with a password made for that run.

## Startup checks

- The app stops at startup if the `PhotographyProject` connection string is missing, or if `Gallery:ExcludedPhotographerId` or `Booking:ReservationFee` is not above 0. All are in `Program.cs`; none is tested.
- The app also stops if the `Email` settings are partly filled in or invalid. With none it starts and sends no emails. The checks are in `Program.cs`; not tested. `set-password` does not run them.
- SQL Server connections use EF Core's default retry policy, through `EnableRetryOnFailure` in Infrastructure's `DependencyInjection.cs`. A manual transaction must therefore run through the execution strategy, as in `BookingRepository`.
