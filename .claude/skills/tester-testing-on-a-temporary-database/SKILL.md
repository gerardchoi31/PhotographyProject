---
name: tester-testing-on-a-temporary-database
description: Use when testing a change to booking, approving, cancelling, signing in, changing a password or anything else that saves data, to run the site on a throwaway database with made-up data and email turned off. Run by the tester agent.
---

# Testing on a temporary database

`temporary-site.ps1`, beside this file, runs a copy of the site on a new database made from `create_tables.sql`. Here you may book, approve, cancel, sign in and change passwords. The real database, user secrets and email are not used.

It needs PowerShell 7.4 or later, `sqlcmd`, and SQL Server as the local default instance. If one is missing, report these flows as not tested.

## Steps

Run from the repository root. Use the same scratch folder each time, outside the repository.

1. Start it, which takes about half a minute because it builds the site:

   ```
   pwsh -NoProfile -File .claude/skills/tester-testing-on-a-temporary-database/temporary-site.ps1 start -Folder <scratch folder>
   ```

   It prints the address, the sign-in details and the log file. It fails, and cleans up, if the site is not on the temporary database.
2. Test the flows the change affects, only at the printed address. Port 5251 is the real site.
   - Load each form first and send its hidden fields and cookies back with the post, for example with `Invoke-WebRequest -SessionVariable`.
   - Start from the page each time: links hold encrypted tokens, never IDs.
   - Try the refusals too: a time already taken, signed out, and another photographer's booking.
3. Check what was saved, or add rows a test needs:

   ```
   pwsh -NoProfile -File .claude/skills/tester-testing-on-a-temporary-database/temporary-site.ps1 query -Folder <scratch folder> -Sql "SELECT * FROM dbo.Schedules"
   ```

4. Always stop it, even when a test fails. This drops the database and deletes the copy and its log:

   ```
   pwsh -NoProfile -File .claude/skills/tester-testing-on-a-temporary-database/temporary-site.ps1 stop -Folder <scratch folder>
   ```

The copy does not change when the code does. After a fix, stop it and start again.

## The made-up data

| Photographer | For testing |
|---|---|
| Main Brand (ID 1) | Must not appear in the gallery or booking form |
| Temporary Alpha (ID 2) | Portrait, 2 hours, and Wedding, 8 hours. Has a pending booking in 7 days (2 to 4 PM), an approved one in 8 days, a cancelled one in 9 days and a past one |
| Temporary Beta (ID 3) | No event types, must change the password first. Has a pending booking in 7 days |

There are no pictures or QR codes. Add rows with `query` if a test needs them.

## Limits

- Use only this script to create, query or drop a database. Never run `sqlcmd` yourself, or point the site at another database.
- Use made-up details and `@example.com` addresses.
- After 5 bookings or 10 sign-in attempts the site refuses more, as it should. Restart it to go on.
- List what this cannot show as not tested: real emails, because nothing is sent, and clicks in the booking popup.

## Report

Say which flows ran on the temporary database, and that it was dropped. If `stop` failed, give the database name so the owner can remove it.
