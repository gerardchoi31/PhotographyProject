# Conventions

Rules for code in this repository, taken from the existing code. Commands and project layout are in `CLAUDE.md`; behaviour is in `specs/`.

If existing code breaks a rule here, report it instead of copying it. Ask before adding a new convention or a new package.

## Architecture

- Dependencies point inward: Web and Infrastructure → Application → Domain. Domain references nothing.
- Domain holds entities only: no EF Core, ASP.NET Core or configuration code.
- Application holds use cases, the interfaces they need, options and result records. It has no EF Core or ASP.NET Core reference.
- Infrastructure implements Application's interfaces. All database access lives here.
- Web handles HTTP and display only. Pages and endpoints call Application interfaces, never the DbContext or a repository.
- Group Application code by feature (`Gallery`), not by kind (`Services`, `Interfaces`).
- Application and Infrastructure register their own services in `DependencyInjection.cs`, through `AddApplication` and `AddInfrastructure`.

## SOLID in practice

- One reason to change per class: `GalleryService` decides, `PictureRepository` queries, `ImageContentType` detects.
- Depend on interfaces across project boundaries. Do not add an interface for a class used only inside its own project.
- Keep interfaces small and specific to a feature. No generic repository.

## C#

- Target `net11.0`, with nullable reference types and implicit usings on.
- Warnings are errors (`Directory.Build.props`). Fix them; do not suppress them.
- File-scoped namespaces that match the folder. One type per file, named after the type.
- Classes and records are `sealed` unless `static`.
- Implementations are `internal`. Make a type `public` only when another project needs it.
- Use primary constructors for dependencies, and expression bodies for single-expression members.
- Use positional records for results passed between layers. Entities use `init` properties, with `required` where the column is required.
- Private fields are `_camelCase`.
- Return `null` for "not found", typed as nullable. Return an empty list, never `null`, for "no results".
- Comments explain why or state a contract, not what the code does.

## Async

- Anything that does I/O is async all the way up, and its name ends in `Async` (except test methods).
- Pass a required `CancellationToken cancellationToken` as the last parameter, down to EF Core. Never use `.Result` or `.Wait()`.

## Data access

- `create_tables.sql` defines the schema. There are no EF migrations: update the script, the database and any affected mapping together.
- Changing the database itself needs the owner's approval. Never drop or overwrite data to make a change fit.
- One `IEntityTypeConfiguration<T>` per entity, in `Persistence/Configurations`. No mapping attributes on entities.
- SQL key columns are `<Table singular>ID` (`PhotographerID`). Entities use `Id` and map the name.
- Constraints are named: `PK_<Table>`, `FK_<Table>_<Referenced>`, `UQ_<Table>_<Column>`, `DF_<Table>_<Column>`.
- Project to a record in the query and select only what is needed. Never load `ImageData` in a list.
- Order lists explicitly. Use `AsNoTracking()` when a read-only query returns entities; it is harmless on projections.
- No SQL built by joining strings.

## Web

- Pages are Razor Pages with a `sealed` `PageModel`. Leave out the code-behind when a page has no logic.
- Routes that return no page are minimal API endpoints in `Endpoints`, one static class per area with a `Map...Endpoints` method.
- Link to pages with `asp-page`, and add `asp-append-version="true"` to CSS and static images.
- Let Razor encode output. Do not use `Html.Raw` on stored or user data.
- Use semantic HTML: headings in order, `alt` on every image, sections labelled by their heading.
- Styles go in `wwwroot/css/site.css`, using its colour variables. No inline styles, CSS framework or external fonts.
- Layouts work on narrow screens, and links and buttons show a visible focus outline.
- Do not reword text supplied by the owner.

## Configuration and security

- Bind settings to an options class with a `SectionName` constant, and validate it with `ValidateOnStart`.
- Fail at startup when required configuration is missing.
- No passwords, keys or production connection strings in the repository.
- Do not trust stored or submitted data: detect image types from their bytes, and return 404 for anything unsupported.
- No personal details of photographers or customers in code, tests, logs or documents. Use made-up values in tests.

## Tests

- xUnit, in `tests/`, with folders that mirror the project under test.
- Name tests `Method_does_something_when_condition`.
- Test Application through the service, and Web through HTTP, with small hand-written fakes. No mocking library.
- Unit tests do not use the real database.
- New behaviour in Application comes with tests, including its "not found" and invalid cases.

## Specs

- Read `specs/context/README.md` and the matching spec before changing an area.
- Update affected spec statements in the same change.
- A new spec, or a rewrite, is drafted and shown to the owner before it is saved.

## Git

- Create a branch for each new feature before changing any files, starting from an up-to-date `main`. Do not build features directly on `main`.
- Name it `feature/<short-name>`, for example `feature/booking-form`.
- Move it to `main` once the build and tests pass.
