---
name: writing-codebase-specs
description: Use when asked to create, write, or update specs that explain how a codebase or an area of it works, or when changing code in an area that already has a spec.
---

# Writing codebase specs

A spec is a file Claude reads before changing part of a project: what it does, where it lives, the rules it enforces, and the traps. Specs are read when needed, not at the start of every session, so they can hold the detail that does not fit in `CLAUDE.md`.

This works for any kind of project: a web service, a frontend or mobile app, a library, a command-line tool, a data pipeline, infrastructure code. Describe the project in front of you, in its own terms; do not map it onto a kind of project you know from elsewhere.

Every statement in a spec must come from this repository or from the user. A wrong spec is worse than no spec, because the next session trusts it and undoes working code to match it.

## Which steps apply

- **Creating specs, or rewriting one:** steps 1 to 7. Nothing is written until the user approves the text.
- **Changing code that already has a spec:** step 8 only. Update the affected statements in the same change and report what you updated.

## 1. Find the folder

- If the project already has specs (`spec/`, `specs/`, `docs/spec/`, or a `docs/` folder organised by area), use them. Follow their location, layout and headings wherever this skill says `specs/`.
- Look for design records too (`docs/adr/`, `docs/decisions/`). Specs link to them; they do not copy them.
- Otherwise propose this layout, and create it only after the user approves in step 6:

```text
specs/
  context/          project-wide context
    README.md       how to use the specs, a map of every file, and the upkeep rules
    overview.md     what the project does, who uses it, its entry points
    architecture.md what each part of the code is for, and how work flows through them
    schema.md       the data model
    <concern>.md    one file per cross-cutting concern, e.g. data-access.md, auth.md,
                    caching.md, errors.md, configuration.md, testing.md
  features/
    <feature>.md    one file per feature
```

## 2. Propose the set of files

Read `CLAUDE.md` (including any in subfolders and any files it imports), the README, and the code layout. Then propose a list of files with one line each on what it covers. Only list what this project actually has.

- `context/README.md`: always. How to use the folder, the map, and the upkeep rules from step 7.
- `context/overview.md`: what the project does, who or what uses it, and its entry points (routes, screens, commands, public API, jobs, event handlers, pipeline stages).
- `context/architecture.md`: what each part of the code (layers, modules, packages, feature folders, or a flat layout) is responsible for and must not do, why the boundaries are where they are, how one request, event, or run moves through the parts, where each kind of new code belongs, and which boundary rules a test or tool enforces.
- `context/schema.md`: the data the project owns or depends on: database tables or collections, entities and their relationships, stored files, message and API payload formats, or the core types of a library. Leave it out if there is no data model worth describing.
- `context/<concern>.md`: one per cross-cutting concern that has real rules in this code, such as data access, authentication and authorisation, caching, error handling, configuration, logging, state management, testing, build and release.
- `features/<feature>.md`: one per feature. A feature is something a user or caller sees (an endpoint group, a screen or flow, a command, a public function group, a job), not a folder.

If `CLAUDE.md` or the README already covers something, such as build commands or the folder layout, link to it instead of repeating it.

Show the list and ask which files to write first, unless the user already said. For a large project, suggest `context/README.md`, `context/overview.md`, `context/architecture.md`, and the one or two features or concerns the user is about to work on. A few correct specs are worth more than a full set of thin ones.

## 3. Gather evidence for each file

Read the code the spec describes; do not describe code from its file or folder names.

For each statement you plan to write, record where it came from:

- **Entry points:** where each one is defined, with its file.
- **Flow:** the chain of calls from an entry point to its data or side effects and back, read in order.
- **Rules:** validation, permission checks, filters, ordering, limits, default values, how errors are reported to the caller. Find the code that enforces each rule, and the test that fails if the rule is removed. If no test covers it, write that down.
- **Data:** what the code reads and writes (databases, files, external services, queues, device storage, configuration keys), and any quirks of that data the code works around.
- **State and timing:** caching, retries, background work, scheduling, concurrency, with their keys, lifetimes, and settings.

Grounding rules:

- Name files, types, functions, tests, configuration keys, and tables exactly as they appear, in backticks. A reader must be able to search for every name.
- If you did not read it, do not write it. "Probably", "should", and "typically" have no place in a description of what the code does.
- A claim that something is missing ("no logout", "no validation", "not tested") is a statement too: search for it before writing it.
- If the code does something two ways, say so and name both places. Do not pick one as "the" pattern; ask the user which one is the target (step 4).

## 4. Find the reasons, or ask for them

The code shows what the project does. The valuable part of a spec is why, and above all which obvious simplifications would break something. Look for reasons in this order, and cite what you find:

1. Comments next to the code.
2. Commit messages for the lines involved (`git log -L`, `git log -S "<name>"`, `git blame`), including issue or ticket references.
3. Tests whose names or assertions state the intent.
4. Design records, pull request descriptions, and existing documents.

When no source gives a reason, do not supply one. Collect these as questions for the user, in one short list per spec:

- Why a rule that looks arbitrary is there.
- Which approaches were tried and rejected, and why.
- Which parts look wrong but are deliberate.
- What is intentionally unimplemented, and which behaviour the tests cannot prove.
- Anything that caused an incident or confused someone new to the code.

If the user does not know, leave the point out or list it under "Open questions". Never turn a guess into a reason.

## 5. Draft the spec

Draft in your reply, not on disk: do not create or edit any spec file or `CLAUDE.md` until the user has approved the text in step 6.

Write for someone who has never seen this part of the project and must change it safely. Do not narrate the code line by line. Spend the words on what a reader cannot quickly get from reading it.

A feature spec usually has these parts. Leave out a part that has nothing true to say:

```markdown
# <Feature name>

<One paragraph: what it does and who uses it.>

| Entry point | Result | Code |
|---|---|---|
| `<route, screen, command or function>` | <what it returns or does> | `<folder or file>` |

## Rules
- <Rule stated as behaviour.> Enforced in `<file>`; test `<test name>`. <Why, with its source.>

## Deliberate choices
- <Something that looks like it could be simplified, what breaks if it is, and the source:
  a comment, commit, test, design record, or the user's answer.>

## Data
<What it reads and writes. Link to context/schema.md or the concern file
instead of repeating it.>

## Known gaps
- <Deliberately unimplemented behaviour, and what the tests cannot prove.>

## Open questions
- <Anything neither the code nor the user could answer.>
```

Context files follow the same idea with headings that suit the subject: the rules, the deliberate choices, and the gaps, each with its source.

- Every "why" needs its source next to it. Something is a deliberate choice only if a comment, commit, test, design record, or the user says so. If you worked the reason out yourself, it is an open question, however plausible it sounds.
- State each fact once, in the file that owns it, and link to it from others.
- Never include secrets, connection strings, personal data, or production hostnames. Name the configuration key instead.
- Split a file that grows past a few hundred lines.

## 6. Show the drafts, then write

Show the user the full text of each draft, not a summary, with the evidence for each statement. Mark every statement that is inferred rather than read from code or confirmed by them. Include the `## Specs` section from step 7. Then stop and wait for the user's answer.

When the user answers:

- Write only what they approved, with their changes, plus what they told you in their answers. A point they were unsure about stays an open question or is left out, as they said.
- Write the `## Specs` section, listing only the spec files that exist.
- Check that every spec path in that section, and every file, type and test named in the specs, exists. You are done only when they all do.

## 7. Connect the specs to CLAUDE.md

Specs only help if Claude knows to read them.

- In `specs/context/README.md`, keep the map of every spec file and state the upkeep rules: a new feature gets a new spec; a change to a feature or concern updates its spec in the same change; deleting a feature deletes its spec and its map entry.
- Add a `## Specs` section at the end of the project's root `CLAUDE.md`. If the section already exists, update it instead of adding a second one. If the project has no `CLAUDE.md`, include a minimal one holding only this section in the drafts. If `CLAUDE.md` only imports another file, ask the user which file to edit.
- Write spec paths in backticks, not as `@path` imports. An import loads the file into every session, which defeats the purpose of reading specs only when needed.
- The section routes to the specs; it does not repeat what they say. Use this form and adapt the wording to what the user approves:

```markdown
## Specs

Read `specs/context/README.md` before starting work, then the spec for the area you are changing:

- <area, feature, or folder>: `specs/features/<feature>.md`
- <cross-cutting concern>: `specs/context/<concern>.md`

A change to a feature or concern updates its spec in the same change. A new feature gets a new spec, listed here and in `specs/context/README.md`.
```

- When you add, rename, or delete a spec later, update this section and the map in the same change.

## 8. Keep specs true

- When you change code in an area that has a spec, read the spec first, and update the statements your change affects in the same change. This needs no separate approval; tell the user what you updated. A new spec or a rewrite goes through steps 1 to 7.
- Re-check every file, type, and test name the spec cites in the parts you touched.
- When a spec and the code disagree, the code is what runs. Do not change code to match a spec without asking; report the difference and ask which one is wrong.
- Remove or correct statements that your change made untrue. If you can no longer verify another statement, report it rather than leaving it unmentioned.

## Avoid

- Writing a spec from file names, folder names, or a generic idea of how such projects are built.
- Inventing reasons, history, or ticket numbers.
- Copying commands or layout that `CLAUDE.md` or the README already holds.
- Describing every class or function; describe behaviour, rules, and traps.
- Writing all the specs at once for a large project before the user has seen one.
- Saying you are done while a path named in a spec or in the `## Specs` section does not exist.
