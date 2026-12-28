# Schema

Defined in `create_tables.sql`. How to change it is in `CLAUDE.md`. All primary keys are `INT IDENTITY(1,1)`.

| Table | Required columns | Optional columns |
|---|---|---|
| `Photographers` | `PhotographerID`, `FirstName`, `LastName`, `Email` | `Phone` |
| `Customers` | `CustomerID`, `PhotographerID`, `FirstName`, `LastName` | `Email`, `Phone` |
| `Schedules` | `ScheduleID`, `CustomerID`, `PhotographerID`, `ScheduleDate`, `ScheduleTime` | `Location`, `Notes` |
| `Pictures` | `PictureID`, `PhotographerID`, `UploadedAt` | `Title`, `FilePath`, `ImageData` |
| `Portfolio` | `PortfolioID`, `PhotographerID`, `Title` | `Description` |

## Rules

- `Photographers.Email` is unique (`UQ_Photographers_Email`). `Phone` is not, and photographers may share one.
- Each customer belongs to exactly one photographer.
- Foreign keys do not cascade, so a photographer or customer with related rows cannot be deleted.
- `Pictures.UploadedAt` defaults to the server's local time (`SYSDATETIME()`).

## Deliberate choices

- `ScheduleDate` (`DATE`) and `ScheduleTime` (`TIME(0)`) are separate columns. Do not merge them. (Owner request)
- `Pictures.ImageData` stores the image file itself, and `FilePath` is optional. (Owner request)

## What the site maps

- `Photographer`: ID, first name and last name. `Email` and `Phone` are not mapped.
- `Picture`: ID, photographer, title and image data. `FilePath` and `UploadedAt` are not mapped.
- `Customers`, `Schedules` and `Portfolio` have no entities.

## Known gaps

- A schedule's photographer can differ from its customer's photographer.
- Nothing prevents two schedules for the same photographer at the same date and time.
- A picture can have neither `FilePath` nor `ImageData`.
- Pictures are not linked to a portfolio.
- No test checks the EF mapping against the real database.

## Open questions

- May a schedule use a different photographer from the customer's own?
- How should pictures relate to portfolios?
