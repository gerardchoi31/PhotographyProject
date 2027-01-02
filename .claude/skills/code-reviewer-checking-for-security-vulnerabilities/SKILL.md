---
name: code-reviewer-checking-for-security-vulnerabilities
description: Use when reviewing a change, or when asked for a security check of the site, to look for security vulnerabilities such as missing sign-in checks, one photographer reaching another's bookings, injection, exposed personal data, secrets and unsafe packages. Run by the code-reviewer agent.
---

# Checking for security vulnerabilities

Look at the change as someone trying to misuse the site would. The site holds customers' names, contact details and bookings, and its repository is public.

## Scope

- In a review of a change, check the changed code and what it reaches: who can call it, and where its data comes from and goes. In a repeat review, check only the fixes.
- When asked to check the whole site, go through every page handler and endpoint in `src/BadCousins.Web`, then the rest of `src/`.
- Skip areas the change cannot affect. If it touches only documents or styles, check those for secrets and personal data, and stop there.
- Read the code only. Do not attack the running site, submit forms to it, or read customers' data from the database.

## Steps

1. List the ways in that the change adds or alters: page handlers (`OnGet`, `OnPost` and named ones), endpoints, form fields, query values, tokens, settings and stored text that is shown or emailed.
2. For each one, go through the checks below that apply. Follow the value from where it enters to where it is used.
3. Search the changed projects for risky calls. A hit is a place to read, not a finding:

   ```
   git grep -n -E "Html\.Raw|HtmlString|FromSqlRaw|ExecuteSqlRaw|SqlQueryRaw|IgnoreAntiforgeryToken|DisableAntiforgery|AllowAnonymous|innerHTML|insertAdjacentHTML|outerHTML|document\.write|eval\(|Process\.Start|TrustServerCertificate|ServerCertificateValidationCallback|\bRedirect\(" -- src
   ```

4. If a `.csproj` or `.props` file changed, or the whole site is being checked, look for packages with known vulnerabilities. It needs the internet; if it cannot run, say so:

   ```
   dotnet list BadCousins.slnx package --vulnerable --include-transitive
   ```

## Checks

- **Who may use it:** pages and endpoints are public unless they say otherwise. One that shows or changes a photographer's data needs `[Authorize(Policy = DependencyInjection.OwnPasswordPolicy)]`, or the same policy on an endpoint. `/ChangePassword` has plain `[Authorize]` on purpose.
- **Whose data it is:** the photographer's ID comes from the signed-in identity, never from the form, address or token. The query itself filters by it, for reads and for updates. Another photographer's booking gives 404.
- **IDs in addresses:** made and read with `LinkTokens`, with the right `LinkKind`. A token hides an ID but gives no permission, so the checks above still apply.
- **Changing data:** only through POST, never GET. Razor Pages check the antiforgery token themselves. A minimal API endpoint does not do so for every kind of request, so it must check, as `SignOut` does.
- **Submitted values:** checked on the server for presence, length, range and allowed choices, even when the browser or `booking.js` checks them too. Prices, lengths and end times come from the database, not the form. Watch for page properties with `[BindProperty]` that a visitor should not be able to set.
- **Database:** LINQ or parameters. No SQL built by joining strings.
- **Output:** Razor encodes it. Text put into HTML emails goes through `WebUtility.HtmlEncode`. Scripts use `textContent` for values. Stored addresses are checked before they become links, as `FacebookAddress` does.
- **Emails:** no submitted text in headers without checking for line breaks, and no way for a visitor to choose who else gets an email or to send many.
- **Redirects:** only to the site's own pages. An address from the request goes through `Url.IsLocalUrl` or `LocalRedirect`.
- **Images:** the type is detected from the bytes with `ImageContentType`, never taken from a name or a submitted type, and sent with `nosniff`.
- **Sign-in and passwords:** wrong email and wrong password look the same and take about as long. Attempts go through `SignInLimit`. Passwords are only stored hashed by `IPasswordHasher`. Cookies keep `HttpOnly` and `SameSite`, and a password change still ends other sessions.
- **Too much use:** a public route that saves data, sends email or does heavy work has a limit, as `BookingLimit` does. Lists and date ranges taken from the request have a maximum.
- **Two requests at once:** a check followed by a save cannot be passed twice. Bookings use a serializable transaction; approving and cancelling use one filtered update.
- **Personal data and errors:** no names, emails, phone numbers, passwords or tokens in logs, error pages, addresses or public pages. Visitors never see exception details.
- **Secrets:** no passwords, keys, real addresses or production connection strings in any file, test, document or workflow. Look at the change's commits too: removing a secret in a later commit does not remove it from a public repository.
- **Workflows and agents:** `.github/workflows` keeps read-only access and pinned actions. Agents, skills, hooks and scripts get no wider access than their job needs.

## Before reporting

- Describe the attack in one sentence: who does what, and what they get. If you cannot, drop the finding.
- Look for protection elsewhere first: the framework, a policy, the service or the query.
- Leave out items listed under "Deliberate choices" or "Known gaps" in the specs, unless the change makes them worse.
- If you find a real secret or real personal data, give the file and line and say what kind it is. Never repeat the value. Say that a secret must be replaced, because deleting it is not enough.

## Report

Put the findings in the review's own list and format, with the attack sentence as what goes wrong, and name the missing test if one should have caught it. Use these levels:

- **Critical:** a visitor or photographer can reach or change data that is not theirs, get past sign-in, run their own SQL or script, or read a secret.
- **Important:** a real weakness that needs something else to go wrong first, or a missing limit on a public route.
- **Minor:** extra protection that is cheap and fits the conventions.

Add one line to the verdict for security: **No problems found** or **Problems found**, with the checks you made and any you could not. Never say that the site is secure: you checked only what you list.
