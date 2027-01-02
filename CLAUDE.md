# Bad Cousins Photography

Website for a photography business: ASP.NET Core Razor Pages on .NET 11, EF Core 11 and SQL Server.

## Commands

Run from the repository root.

```
dotnet build BadCousins.slnx
dotnet test BadCousins.slnx
dotnet run --project src/BadCousins.Web      # http://localhost:5251
dotnet run --project src/BadCousins.Web -- set-password      # set or reset a photographer's temporary password
```

Run a single test with `dotnet test tests/BadCousins.Application.Tests --filter "FullyQualifiedName~<name>"`, or `tests/BadCousins.Web.Tests` for a Web test and `tests/BadCousins.Infrastructure.Tests` for a database test.

The database tests need a SQL Server: the local default instance, or the one in the environment variable `BADCOUSINS_TEST_SERVER` (a connection string). They create temporary databases, named `BadCousinsTests_` and a random value, and drop them afterwards. They never open `Photography_Project`.

`Directory.Build.props` treats warnings as errors in every project, including NuGet warnings.

## Architecture

Clean architecture. Dependencies point inward: Web and Infrastructure → Application → Domain.

| Project | Contents |
|---|---|
| `src/BadCousins.Domain` | Entities (`Photographer`, `Picture`, `Customer`, `Schedule`, `EventType`, `Rate`, `QRCode`), no dependencies |
| `src/BadCousins.Application` | `IGalleryService`, `IPictureRepository`, `IFaqService`, `IFaqRepository`, `IBookingCalendarService`, `IBookingTimeService`, `IBookingAvailabilityService`, `IBookingService`, `IBookingRepository`, `IPhotographerContactRepository`, `IPaymentCodeRepository`, `IAccountService`, `IPhotographerBookingService`, `IEmailSender`, gallery, booking, frequently asked questions, email, sign-in and password logic, options, image type detection |
| `src/BadCousins.Infrastructure` | `PhotographyDbContext`, entity configurations, repositories, password hasher, SMTP email sender |
| `src/BadCousins.Web` | Razor Pages, picture and sign-out endpoints, encrypted link tokens, sign-in cookie, `set-password` command, settings, static files |
| `tests/BadCousins.Application.Tests` | xUnit tests using hand-written fake repositories |
| `tests/BadCousins.Infrastructure.Tests` | xUnit tests of the repositories and EF mapping, on a temporary SQL Server database made from `create_tables.sql` |
| `tests/BadCousins.Web.Tests` | xUnit tests that run the site in memory through HTTP, with fakes for the database and email |

- Web references Infrastructure only to call `AddInfrastructure` in `Program.cs`. Pages and endpoints use Application interfaces, never the DbContext.
- Application and Infrastructure each register their own services in `DependencyInjection.cs`. Implementations are `internal`.

## Pages and routes

- `/` (`Pages/Dashboard.cshtml`): logo, About us, photographers' pictures, each photographer with a Book now link and, when stored, a Facebook link, then frequently asked questions answered from the database and, for the reservation fee, the settings.
- `/Book` (`Pages/Book.cshtml`): booking form with photographer, one of the photographer's event types shown with its price and length, up to two month calendars and start times. The event type's hours decide when the booking ends. Book opens a popup for the customer details. Taken times and fully booked dates are crossed out; `wwwroot/js/booking.js` refreshes them and opens the popup, and the page works without it. Saves to `Customers` and `Schedules`.
- `/BookingConfirmed` (`Pages/BookingConfirmed.cshtml`): shown after a booking is saved.
- `/SignIn`, `/ChangePassword`, `/Bookings`: photographers sign in and see only their own bookings. POST `/SignOut` (`Endpoints/AccountEndpoints.cs`) signs out.
- `/CancelBooking/{token}` (`Pages/CancelBooking.cshtml`): a signed-in photographer confirms cancelling one of their own bookings, then sees the result.
- `/Error`: error page used outside Development.
- `/pictures/{token}` (`Endpoints/PictureEndpoints.cs`): serves image bytes from the database with an ETag.

## Database

Database `Photography_Project` on the local default SQL Server instance, using Windows authentication.

- `create_tables.sql` is the source of the schema. There are no EF migrations: change the database and this script together, then update the entity configurations if the change affects mapped columns.
- The script only creates tables, so it fails if they already exist.
- Key columns are named like `PhotographerID`; entities use `Id` and map the name in their configuration.

| Table | Foreign keys |
|---|---|
| `Photographers` | none |
| `Customers` | `PhotographerID` |
| `Schedules` | `CustomerID`, `PhotographerID` (date, start time and end time are separate columns) |
| `Pictures` | `PhotographerID` |
| `QRCodes` | `PhotographerID` |
| `Portfolio` | `PhotographerID` |
| `Questions` | none |
| `EventType` | `PhotographerID` |
| `Rates` | `PhotographerID`, `EventTypeID` |

All except `Portfolio` and `Questions` are mapped in EF.

## Behaviour to know about

- The gallery, the booking form and the frequently asked questions leave out the photographer set in `Gallery:ExcludedPhotographerId` (`appsettings.json`, currently 1, the main brand).
- Images are stored in `Pictures.ImageData`. `FilePath` is optional and the site doesn't use it, so rows without `ImageData` don't appear.
- The database stores no content type. `ImageContentType` detects JPEG, PNG, GIF and WebP from the leading bytes; anything else returns 404.
- Addresses never contain a database ID. Make and read them with `LinkTokens` (`src/BadCousins.Web/Links`); see "IDs in addresses" in `specs/context/architecture.md`.
- List queries must not load `ImageData`; project to `GalleryPicture` instead.
- A cancelled booking stays in `Schedules` with `CancelledAt` set. Anything that treats a schedule as taking up time must leave cancelled ones out, by starting from `BookingOverlap.TakingUpTimeOf`.
- The main logo is the static file `wwwroot/images/bad-cousins-logo.jpg`, not a database record. `logos/` holds the original image files.
- The connection string `PhotographyProject` is only in `appsettings.Development.json`. Other environments must supply it, for example through `ConnectionStrings__PhotographyProject`; the app won't start without it.
- Each network address can save 5 bookings in 24 hours (`BookingLimit`); restarting the site resets it. Behind a reverse proxy every visitor would share that limit, so configure forwarded headers before hosting the site there.
- Approval emails and the frequently asked questions give the reservation fee, `Booking:ReservationFee` in `appsettings.json` (currently 500 pesos, required). The emails also show the photographer's images from `QRCodes` in the email itself.
- The photographer and the customer are emailed when a booking is made, and the customer again when it is approved or cancelled. Without `Email` settings nothing is sent, and the page says so. See Email settings.

## Email settings

The repository is public, so never commit these values, including addresses. In Development, keep them in user secrets. Run from the repository root and restart the site afterwards:

```
dotnet user-secrets set "Email:Host" "smtp.example.com" --project src/BadCousins.Web
dotnet user-secrets set "Email:UserName" "<user name>" --project src/BadCousins.Web
dotnet user-secrets set "Email:FromAddress" "<sending address>" --project src/BadCousins.Web
dotnet user-secrets set "Email:Password" (Read-Host "Password") --project src/BadCousins.Web
```

The last line is for PowerShell and keeps the password out of the shell's history. Set all four or none: the site does not start with only some.

- Elsewhere, use environment variables: `Email__Host`, `Email__UserName`, `Email__Password`, `Email__FromAddress`.
- `Email:Port` (default 587) and `Email:FromName` (default "Bad Cousins Photography") are optional. The connection always uses TLS, and port 465 is not supported.
- Gmail uses `smtp.gmail.com` with port 587, and needs an app password instead of the account's own.

## Conventions and agents

Follow `CONVENTIONS.md` when writing or reviewing code. Four agents are in `.claude/agents`: `business-analyst` turns Jira tickets into briefs and comments on them when the work is finished, `feature-developer` builds changes, `tester` tests them (flows that save data on a throwaway database, with the `tester-testing-on-a-temporary-database` skill) and `code-reviewer` reviews them, including for security with the `code-reviewer-checking-for-security-vulnerabilities` skill. Only `feature-developer` edits files. A hook in `.claude/settings.json` gives a reminder of the steps below whenever `feature-developer` is launched.

Each time `feature-developer` finishes a change, before reporting it as done:

1. Run `tester`, then `code-reviewer`, one after the other because both build the solution. The reviewer checks security, clean architecture, SOLID and best practices as well as bugs. Give it the tester's build and test result, so it does not run them again.
2. If the tester reports failures or the reviewer reports findings in the change, of any severity, send them to `feature-developer` to fix right away, without asking the user first. Then repeat step 1 for the fixes only, with new `tester` and `code-reviewer` agents given just the findings and the files the fixes changed.
3. Stop after three rounds of fixes, or when the developer disputes a finding, and tell the user what is left.
4. Do the upkeep once the fixes are finished, before committing. Compare the whole change with the docs and correct what it made untrue: the affected specs, this file, `CONVENTIONS.md`, and `create_tables.sql` against the entities and `specs/context/schema.md`. Check that every file, type and test named in the parts you touched exists, and that a new or deleted spec is listed or removed in both places under Specs. A new spec is drafted and shown to the user before it is saved. Tell the user what was updated, or that nothing needed it.

Findings listed as **Needs the owner** or **Already there** go to the user instead of the developer.

For work that comes from a Jira ticket, run `business-analyst` first. When its status is **Needs answers**, ask the user its questions before building. Then give `feature-developer` the whole brief, with the answers added, and give `tester` and `code-reviewer` the same brief as the original request. The analyst needs the `atlassian` MCP server, signed in through `/mcp`.

When a ticket's work is finished, meaning the steps above are done and the change is committed, run `business-analyst` again to comment on the ticket, without asking the user first. It follows the `business-analyst-commenting-on-finished-tickets` skill and has no shell, so give it the ticket key, the branch and commit, the pull request link if there is one, the output of `git diff --name-status main...HEAD`, the brief, a summary of the change and the tester's result. Run it again if later commits change the same ticket's work, so the comment is updated. Tell the user what was posted.

## Specs

Read `specs/context/README.md` before starting work, then the spec for the area you are changing:

- What the site does, pages and routes: `specs/context/overview.md`
- Project boundaries, where new code goes: `specs/context/architecture.md`
- Tables, columns, EF mapping: `specs/context/schema.md`
- Photographers' pictures, image serving: `specs/features/gallery.md`
- Booking calendar, times and saving bookings: `specs/features/booking.md`
- Photographer sign-in and bookings page: `specs/features/photographer-bookings.md`
- Frequently asked questions on the home page: `specs/features/faq.md`

A change to a feature or concern updates its spec in the same change. A new feature gets a new spec, listed here and in `specs/context/README.md`.
