# Specs

Read this file first, then the spec for the area you are changing. Setup, commands and project layout are in `CLAUDE.md`.

| File | Covers |
|---|---|
| `specs/context/overview.md` | What the site does and its entry points |
| `specs/context/architecture.md` | Request flow, boundaries, where new code belongs |
| `specs/context/schema.md` | Tables, constraints, what the site maps |
| `specs/features/gallery.md` | Photographers' pictures and image serving |
| `specs/features/booking.md` | Booking calendar, times and saving a booking |
| `specs/features/photographer-bookings.md` | Photographer sign-in, passwords and bookings page |
| `specs/features/faq.md` | Frequently asked questions on the home page |

## Upkeep

Checked after each feature is built, as step 4 under Conventions and agents in `CLAUDE.md`.

- A change to a feature or concern updates its spec in the same change.
- A new feature gets a new spec, listed here and in the `## Specs` section of `CLAUDE.md`.
- Deleting a feature deletes its spec and both entries.
- If a spec and the code disagree, report it and ask which is wrong. Do not change code just to match a spec.
