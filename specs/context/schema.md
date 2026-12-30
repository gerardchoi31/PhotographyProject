# Schema

Defined in `create_tables.sql`. How to change it is in `CLAUDE.md`. All primary keys are `INT IDENTITY(1,1)`.

| Table | Required columns | Optional columns |
|---|---|---|
| `Photographers` | `PhotographerID`, `FirstName`, `LastName`, `Email`, `MustChangePassword` | `Phone`, `FacebookAccount`, `Location`, `PasswordHash` |
| `Customers` | `CustomerID`, `PhotographerID`, `FirstName`, `LastName` | `Email`, `Phone`, `EventType` |
| `Schedules` | `ScheduleID`, `CustomerID`, `PhotographerID`, `ScheduleDate`, `ScheduleTime`, `ScheduleEndTime` | `Location`, `Notes`, `CancelledAt`, `ApprovedAt`, `Price` |
| `Pictures` | `PictureID`, `PhotographerID`, `UploadedAt` | `Title`, `FilePath`, `ImageData` |
| `QRCodes` | `QRCodeID`, `PhotographerID`, `ImageData`, `PaymentType`, `AccountName` | `Title` |
| `Portfolio` | `PortfolioID`, `PhotographerID`, `Title` | `Description` |
| `Questions` | `QuestionID`, `QuestionText`, `DisplayOrder`, `IsRequired` | none |
| `EventType` | `EventTypeID`, `PhotographerID`, `Name`, `Hours` | none |
| `Rates` | `RateID`, `PhotographerID`, `EventTypeID`, `Price` | none |

## Rules

- `Photographers.Email` is unique (`UQ_Photographers_Email`). `Phone` is not, and photographers may share one.
- `Photographers.MustChangePassword` defaults to 0 (`DF_Photographers_MustChangePassword`). It is 1 while the password is a temporary one. (Owner request)
- `Photographers.PasswordHash` (`NVARCHAR(256)`) is null until a password is set, and that photographer cannot sign in. (Owner request)
- `Photographers.FacebookAccount` (`NVARCHAR(255)`) holds the address of the photographer's Facebook page, and is null until one is entered. (Owner request)
- `Photographers.Location` (`NVARCHAR(255)`) holds the photographer's location, and is null until one is entered. Only the home page shows it. (Owner request)
- Each customer belongs to exactly one photographer.
- `Customers.EventType` (`NVARCHAR(100)`) holds the name of the event type chosen on the booking form, and is null when the photographer has none to choose from. Older rows hold what the visitor typed. (Owner request)
- Foreign keys do not cascade, so a photographer or customer with related rows cannot be deleted.
- `ScheduleEndTime` must be after `ScheduleTime` (`CK_Schedules_ScheduleEndTime`). (Owner request)
- `Schedules.CancelledAt` (`DATETIME2(0)`) is null until the booking is cancelled, then holds the site server's local time. The row is kept. (Owner request)
- `Schedules.ApprovedAt` (`DATETIME2(0)`) is null until the photographer approves the booking, then holds the site server's local time. A cancelled booking keeps it.
- `Schedules.Price` (`DECIMAL(10,2)`) is the price of the event type when the booking was made, in Philippine pesos. A later change to `Rates` does not change it (Owner request). It is null when the event type had no price, and for bookings made before the column was added. It cannot be negative (`CK_Schedules_Price`).
- `Pictures.UploadedAt` defaults to the server's local time (`SYSDATETIME()`).
- Each QR code belongs to one photographer (Owner request), who can have several. `QRCodes.ImageData` holds the image file itself, as in `Pictures`. Test: `QR_code_is_refused_only_when_the_photographer_does_not_exist`.
- QR codes are for paying the photographer. `QRCodes.PaymentType` (`NVARCHAR(50)`) names the service, such as GCash, and `AccountName` (`NVARCHAR(100)`) the account that is paid. (Owner request)
- `Questions` holds what a customer is asked when booking (Owner request). `DisplayOrder` and `IsRequired` default to 0. It is not linked to a photographer.
- Each event type belongs to one photographer (Owner request), who cannot have the same name twice (`UQ_EventType_PhotographerID_Name`).
- `EventType.Hours` (`INT`) is how long an event of that type lasts, in whole hours. It defaults to 2 (`DF_EventType_Hours`) and must be from 1 to 12 (`CK_EventType_Hours`). (Owner request) Tests: `Event_type_lasts_two_hours_when_none_are_given`, `Event_type_is_refused_when_the_hours_are_out_of_range`, `Event_type_is_accepted_when_the_hours_are_at_a_limit`.
- `Rates.Price` (`DECIMAL(10,2)`) is a fixed price for an event of that type, however long it is (Owner request). It cannot be negative (`CK_Rates_Price`), and each event type has at most one (`UQ_Rates_EventTypeID`).
- A rate and its event type must have the same photographer: `FK_Rates_EventType` covers both columns, using `UQ_EventType_EventTypeID_PhotographerID`.

## Deliberate choices

- `ScheduleDate` (`DATE`) and `ScheduleTime` (`TIME(0)`) are separate columns. Do not merge them. (Owner request)
- `ScheduleTime` is the start and `ScheduleEndTime` (`TIME(0)`) the end of the booking. (Owner request)
- `Pictures.ImageData` stores the image file itself, and `FilePath` is optional. (Owner request)

## What the site maps

- `Photographer`: every column. `Phone` is used only in emails to customers.
- `Picture`: ID, photographer, title and image data. `FilePath` and `UploadedAt` are not mapped.
- `Customer`: every column.
- `Schedule`: every column except `Location` and `Notes`.
- `EventType`: every column, with its `Rate`. The site only reads it. `Hours` decides when a new booking ends.
- `Rate` (`Rates`): every column. Its foreign key covers both the event type and the photographer, as in the database. The site only reads it.
- `QRCode` (`QRCodes`): every column except `Title`. The site only reads it, for approval emails.
- `Portfolio` and `Questions` have no entity, and the site does not use them yet.

## Known gaps

- The database allows a schedule's photographer to differ from its customer's. The booking form always saves the same one.
- The database allows schedules that overlap or have less than an hour between them. The booking form refuses them, ignoring cancelled ones; rows added another way are not checked.
- A picture can have neither `FilePath` nor `ImageData`.
- Pictures are not linked to a portfolio.
- `Customers.EventType` is a copy of the name and is not linked to the `EventType` table, so renaming an event type does not change earlier bookings.
- There is no table for customers’ answers to `Questions`.
- The tests check the EF mapping against `create_tables.sql`, not the real database, so they do not notice when the two differ.

## Open questions

- May a schedule added outside the booking form use a different photographer from the customer's own?
- How should pictures relate to portfolios?
