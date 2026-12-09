# Notes

Each ticket was done on its own branch and merged into `main` through its own pull request, so
each ticket's change and its QA steps can be read separately:

| Ticket | Pull request |
|---|---|
| SP-1431 Visitors can't withdraw consent | #1 |
| SP-1423 Ask visitors again when their consent is a year old | #2 |
| SP-1440 Tidy up the cookie banner | #3 |

Video walkthrough: https://www.youtube.com/watch?v=ddJ9VVL-iSg

All checks pass on `main`: `dotnet test` 24/24, `pnpm test` 14/14, and the production build and
`dotnet format` are clean. No new dependencies were added.

## What I changed and why

### SP-1431: Visitors can't withdraw consent

Two bugs only failed together:

- **Web:** the save effect sent only the categories that were turned **on**, so "Marketing off"
  never reached the API.
- **API:** `SaveAsync` **merged** each save into the stored record, so a category that wasn't sent
  kept its old value.

Fixes:

- **API:** a save is now the visitor's complete answer and **replaces** the stored one, which is what a PUT should do. Every category is stored explicitly: anything not sent counts as not granted, the privacy-safe default. Necessary is always granted by the server.
- **Web:** the banner sends every category, including the ones turned off.
  `ConsentApiService.save` now takes the full `ConsentChoices` type, so a partial save no longer compiles.

I fixed both halves: fixing only the web app would have left the API broken for any other client. The repo's failing test now passes. New tests cover explicit withdrawal, granting again after withdrawing, Necessary always staying on, and the save effect sending turned-off categories (that test fails on the old code).

### SP-1423: Ask visitors again when their consent is a year old

- New `BannerReason.ConsentExpired`, sent as `"consent-expired"`.
- `DecideAsync` treats consent as expired from the **12-month anniversary** of `RecordedAt` and allows only necessary cookies until the visitor chooses again. It uses the existing
  `ConsentDates.HasElapsed` calendar-month helper, so leap years don't shift the date.
- `ConsentDecisionService` now takes the existing `IClock`, and `SaveAsync` stamps `RecordedAt` from the same clock. Saving and expiry agree on the time, and the tests no longer depend on the real date. Before this, the test fixture's consent date would have started failing the tests on its own in September 2027.
- The banner has a heading for the new reason, "It's been a while since you chose your cookie settings", next to the existing policy-change heading. Headings are keyed by reason, so a new reason without a heading fails to compile.
- A JSON contract test pins the exact `reason` strings the web app relies on.

### SP-1440: Tidy up the cookie banner

- **A compact, two-layer design.** The first layer shows a short message with **Reject all** and **Accept all** side by side in the same style, so refusing is as easy as accepting. **Manage preferences** (a native `<details>`) opens a switch per category and **Save choices**.
- While the preferences are open, Save choices is the only action. Without that, it was easy to click Accept all after picking categories and lose the selection; I did exactly that while testing.
- Readable category names with a one-line description each, and its own font. The banner sits outside `<main>`, so it was falling back to the browser's serif default.
- **Accessibility:**
  - switches are native checkboxes with `role="switch"`, drawn in system colours in High Contrast mode
  - visible keyboard focus
  - reduced-motion support
  - a failed save is announced (`role="alert"`), and "Saving…" shows while saving
  - the banner is a named region, not a dialog, because it doesn't block the page
- **For customers:** colours, radius, font and z-index are CSS custom properties, and logical CSS properties make it work on right-to-left sites.
- It stays within the project's 4 kB component style budget. I removed decoration rather than raising the budget.

## Assumptions

- **Consent imported from v1 (no `RecordedAt`) counts as expired.** We can't show it's under 12 months old, so asking again is the compliant choice. The expiry heading doesn't mention "a year" because their age is unknown.
- **"More than 12 months" means from the 12-month anniversary onward.** That's the existing
  `HasElapsed` helper, also used by `RetentionService`. The difference is one instant.
- **If the policy changed and the consent also expired, the policy-change message is shown,** because it's the more specific reason.
- **The expiry period is a fixed 12 months** (`ConsentValidityMonths`), as the ticket states.
- **A save that leaves a category out withdraws it.** That's the opt-in default, and it's what the existing failing test expected.

## Release notes

- `"consent-expired"` is a new `reason` value in the decision API. Any other client that switches on `reason` needs to handle it.
- On release, every visitor imported from v1 sees the banner at once. That's compliant, but
  customers should be told, because consent rates may dip.

## Noticed but left alone (outside the tickets)

- **A save with no `categories` crashes.** `PUT` with `{}` or `"categories": null` returns 500 instead of 400; the endpoint doesn't validate the body.
- **`IConsentStore.FindAsync`'s doc comment is wrong.** It says callers treat a missing record as "all categories granted", but the code (correctly) allows only necessary cookies.
- **Retention never deletes v1 records.** `RetentionService` uses `RecordedAt < cutoff`, which never matches a missing date, so they're kept forever.
- **The `?visitor=` test parameter is live in production code.** `ConsentApiService` lets the URL set the visitor id, so a crafted link can read or overwrite another id's consent.
- **The rate limiter keys on `RemoteIpAddress`** with no forwarded-headers handling. Behind a proxy or CDN, every visitor shares one bucket of 60 requests a minute.
- **The Mongo conventions apply to every type.** `MongoConventions` registers camelCase and
  ignore-extra-elements for all types (`_ => true`), not just this service's documents.
- **Stored data the code doesn't expect.** In `ConsentDocument.ToRecord`, an unknown category in the database makes `Enum.Parse` throw (500 for that visitor). A record missing a category returns a response without it.
- **A failed load hides the banner,** so the visitor is never asked. It's safe, because only
  necessary cookies load, but it's silent.
- **No way to reopen the banner after saving** (a "Cookie settings" link), and **no link to the cookie policy.** Both need changes beyond the banner.
- **Consent dated in the future** stays valid until 12 months after that date.
- **Possible follow-ups:**
  - a per-site expiry period (some regulators expect 6 months)
  - pre-filling the previous choices when asking again
  - dark mode and translations
- **No test goes through the real HTTP endpoint.** The project has no setup for it, and adding one needs a new package (`Microsoft.AspNetCore.Mvc.Testing`). I checked the full request-to-database path by hand against MongoDB instead.

## How I used AI

I used Claude Code throughout, and reviewed and tested everything before merging.
- **Setup:** it checked prerequisites and installed pnpm. When every request returned 404, it traced the cause to a local Windows MongoDB service listening on the same port as the Docker database, so the API was reading an empty database.
- **Planning:** it read the code and proposed an order and a split per ticket, which I adjusted: one branch and one pull request per ticket, `bug/` and `feature/` branch names, and nothing pushed until I had tested it.
- **Implementation:** it traced SP-1431 through both layers and drafted the fixes, tests and pull request descriptions. I asked it to review its own work as a senior developer. That review found the 500 on an empty body and a forced-colours bug in its own switch styling.
- **My decisions:**
  - replacing rather than merging saved consent
  - how v1 imports and the 12-month boundary are handled
  - the two-layer banner, with Reject all on the first layer
  - keeping out-of-scope issues as notes rather than fixes

  I tested each ticket by hand in the browser before merging.

## Appendix: prompt playbook

A cleaned-up version of how I briefed Claude Code for this work, written after it was done. It
isn't a word-for-word transcript: it folds in what I learned along the way, such as fencing each
prompt to a single ticket. Placeholders like `<paste>` mark where the ticket or README text went.

### Ground rules (sent once, first)

```text
Context for this whole session:
- This is a tech test: a .NET 10 minimal API + MongoDB (api/), and an Angular 22 + NgRx app (web/).
- There are three tickets: SP-1431, SP-1423, SP-1440. We'll do them ONE AT A TIME, in the order I give.
- Only work on the ticket I name. Do not start, prepare or implement any other ticket until I ask.
- Keep changes focused on the ticket. If something outside it looks wrong, note it, don't fix it.
- Don't add new dependencies.
- Git: one branch per ticket from the latest main, named bug/SP-xxxx-short-name for bugs and
  feature/SP-xxxx-short-name otherwise. Commit messages start with the ticket ID.
- Never push, open a PR or merge until I explicitly say so. I test everything manually first.
- Before changing anything outside the repo (services, global installs, data), tell me and wait.
Confirm you've understood, then wait for my next message.
```

### 1. Get it running

```text
Here's the README section on running the project: <paste>.
Check the prerequisites on this machine (Docker, .NET 10 SDK, Node, pnpm) and tell me what's
missing before installing anything. Then start MongoDB, the API and the web app, and verify
end to end that the seeded visitors (visitor-recent, visitor-2025, visitor-old-policy,
visitor-v1) come back from the API through the web proxy. If something fails, find the root
cause rather than working around it.
```

### 2. Understand the code and plan (no changes)

```text
Before changing anything, read the API and web code that the three tickets touch and propose a
plan. Here are the tickets and the ground rules from the test: <paste tickets + ground rules +
submission rules>.

For each ticket give me:
- the acceptance criteria mapped to concrete changes (files, layers)
- the edge cases and any decisions I need to make, with your recommendation
- the tests you'd add
- how I can test it manually with the seeded visitors

Also recommend the order to do them in and why. List anything you notice outside the tickets
separately, as notes. Don't write any code yet.
```

### 3. SP-1431: Visitors can't withdraw consent

```text
Implement SP-1431 only, on branch bug/SP-1431-withdraw-consent from the latest main.

Ticket: "A visitor turned Marketing off in the banner and saved, but after reloading the page
Marketing was back on." One API test in the repo reproduces this and fails on purpose.

Explain the root cause and propose a fix before changing anything; I'll decide. Look at both
the API and the web app, not just the failing test.

Once I've agreed the approach:
- Fix the root cause, not just the symptom.
- Add tests that prove the bug: at least one must fail on the old code.
- Run dotnet test, dotnet format --verify-no-changes, pnpm test, a type check and a production
  build. Keep to the repo's .prettierrc (100 characters).
- Verify end to end against the real MongoDB without changing the seeded data, or restore it
  afterwards.
- Commit in small, focused commits. Don't push.

Then give me: the root cause, what changed, the test results, step-by-step manual test cases
(including how to reset the data), and anything you noticed outside the ticket.
```

Review, before I test it myself:

```text
Review your SP-1431 change as a senior reviewer would. Look for:
- edge cases: empty, partial or invalid request bodies, re-granting, Necessary
- gaps in the tests
- ways the bug could come back
Run the edge cases against the API. Fix anything inside the ticket's scope; list anything
outside it as notes. Be honest about what isn't covered.
```

After I've tested it by hand:

```text
I've tested SP-1431 manually and it works. Push the branch and open a PR in my repo with:
- the problem
- the root cause
- what changed
- the tests
- QA test steps (setup, a table of steps and expected results, and how to reset the data)
- out-of-scope notes
Don't merge yet.
```

```text
Merge the PR with a merge commit (not squash), delete the branch, and update my local main.
```

### 4. SP-1423: Ask visitors again when their consent is a year old

```text
Implement SP-1423 only, on branch feature/SP-1423-consent-expiry from the latest main.

Ticket: <paste SP-1423 with its 3 acceptance criteria>.

Before writing code:
- Map each acceptance criterion to the change that meets it. Reuse the existing helpers where
  they fit.
- List the decisions this needs, with your recommendation, and I'll confirm. For example: how
  to treat records with no date, exactly when 12 months is up, and which message wins if the
  policy changed too.

Then:
- The banner must say why the visitor is being asked again, the same way it does for a policy
  change.
- Test the boundaries (just under, exactly at and over 12 months), leap years, records with no
  date, the interaction with policy changes, and choosing again. Pin the reason values the web
  app relies on.
- Run every check (as for SP-1431), verify against the seeded visitors, and commit. Don't push.

Then give me: what changed, the decisions you made, test results, manual test cases with the
seeded visitors, possible improvements, and out-of-scope notes.
```

Then the same review, PR and merge prompts as SP-1431.

### 5. SP-1440: Tidy up the cookie banner

```text
Implement SP-1440 only, on branch feature/SP-1440-banner-design from the latest main.

Ticket: "The banner works but looks unfinished. Give it a clean, minimal design that you'd be
happy to see on a customer's site. Keep the change small and don't add any new dependencies."

Constraints:
- Only the banner's own files, plus at most a one-line export if needed. No changes to state,
  logic or the API.
- Stay within the project's style budget in angular.json. Don't raise the budget.
- Compliance:
  - Reject all must be on the first layer, with the same prominence as Accept all
  - no pre-ticked categories
  - Necessary shown as always on
- Accessibility:
  - native controls, with keyboard support and visible focus
  - High Contrast (forced-colors) mode
  - prefers-reduced-motion
  - save errors announced to screen readers
- Customer-friendly: theme it with CSS custom properties; use logical properties so it works on
  right-to-left sites; give the banner its own font.
- Mobile: a full-width bottom sheet on small screens.

Propose the design first (layout, interaction and why), then implement it. Add tests:
- Reject all stays on the first layer
- choosing categories saves exactly those
- error and saving states
Run every check and commit. Don't push.

Tell me how to review it visually, including mobile, keyboard use and High Contrast.
```

To iterate on the design:

```text
Make the banner more compact and modern. Keep every constraint above, and make sure a visitor
can't lose their per-category choices by clicking a different button. Amend the same commit.
```

Then the same review, PR and merge prompts.

### 6. NOTES.md

```text
Write NOTES.md at the repo root on branch docs/notes, as the submission rules ask: what changed
and why (per ticket, with PR numbers), assumptions, release notes, what I noticed but left
alone, and how I used AI. Be accurate and honest, including where the AI needed correcting.
Re-run the tests to confirm any numbers you quote. Commit, but don't push; I'll review and edit
it first.
```
