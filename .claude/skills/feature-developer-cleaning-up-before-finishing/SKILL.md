---
name: feature-developer-cleaning-up-before-finishing
description: Use after building or fixing something, once the build and tests pass and before reporting it as done, to tidy the code you just wrote without changing what it does. Run by the feature-developer agent.
---

# Cleaning up before finishing

Read your own change once as a reviewer would, and make it as simple as the code around it. `CONVENTIONS.md` has the rules; this is when and how to apply them.

## Scope

- Work only on lines this change added or edited, and code it left unused. Report other problems; do not fix them.
- Behaviour stays the same: pages, messages, queries, and public names that other code uses. If you find a bug in your change, fix it as a bug, with a test, and say so.
- After review findings, tidy only the fixes.

## Steps

1. Look at the change with `git diff HEAD` and `git status --short`, which also shows new files. Skip what you already have in view.
2. Go through this list and fix what you find:
   - **Reuse:** search for a method, type, CSS class or test helper that already does the job. Use it instead of a near copy. Put a rule used in two places in one.
   - **Simplify:** remove dead code, unused parameters and `using` lines, leftover debugging, needless nesting, and options, layers or interfaces nobody asked for.
   - **Name:** use the site's own words (booking, photographer, event type, start time) and the names already used for the same thing. A name says what a value means, not its type.
   - **Split:** break up a method that does more than one job, when the parts are easier to read alone. Do not split only to make it shorter.
   - **Place:** check that each rule is in the right layer, as "Where new code goes" in `specs/context/architecture.md` says.
   - **Tests:** remove tests that check the same thing twice, and make each name say what it proves. Never weaken or delete a test to make tidying pass.
3. Leave it alone when the gain is only taste. Two similar lines are better than an abstraction with one use.
4. If you changed anything, run the build and all the tests again. If tidying broke something, undo that step instead of changing the tests.

One pass is enough.

## Report

One or two lines: what you tidied, or that nothing needed it, and anything you noticed outside your change.
