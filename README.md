# Secure Privacy engineering tech test

Thanks for taking the time to do this. It's a cut-down version of the kind of code we work on every day. A small consent service decides whether a website visitor should see the cookie banner and which categories of cookies they've allowed, and a small Angular app shows the banner.

The task should take 2–3 hours. Please don't go beyond that. We'd rather see focused work and hear what you'd do next than receive something polished.

**We expect you to use AI coding tools** (Claude Code, Cursor, Copilot, ChatGPT, whatever you normally use). We're interested in how you work with them, not whether you can do without them.

## What's in the repo

- `api/` is a .NET 10 minimal API backed by MongoDB 8, plus xUnit tests that use in-memory fakes
- `docker-compose.yml` runs MongoDB locally, and `api/seed/seed.js` fills it with sample data
- `web/` is an Angular 22 app using NgRx (Angular's Redux-style state library), with Vitest unit tests

## Running it

You'll need Docker, the [.NET 10 SDK](https://dotnet.microsoft.com/download), Node.js 22.22.3+, 24.15+ or 26+ (the minimums for Angular 22) and [pnpm](https://pnpm.io/installation) 12.

```bash
# MongoDB on localhost:27017. Sample data is loaded the first time it starts.
# To reset the data, run `docker compose down -v` and start it again.
docker compose up -d

# API on http://localhost:5080
cd api
dotnet run --project src/ConsentService.Api
dotnet test

# Web app on http://localhost:4200 (proxies /api to the API)
cd web
pnpm install
pnpm start
pnpm test
```

One API test fails on purpose. It reproduces the bug in SP-1431 below.

The web app gives each browser a random visitor id. To try a seeded visitor, add `?visitor=<id>` to the URL.

| Visitor id | What's stored |
| --- | --- |
| `visitor-recent` | Consent saved recently |
| `visitor-2025` | Consent saved in May 2025 |
| `visitor-old-policy` | Consent given to an older version of the cookie policy |
| `visitor-v1` | Consent imported from our old platform |

## The task

Please do all three tickets.

### SP-1423 Ask visitors again when their consent is a year old

Our customers want visitors to be asked again once their consent is 12 months old, as regulators expect consent to be refreshed rather than kept forever.

- When a visitor's consent is more than 12 months old, the banner shows again
- Until they choose again, only necessary cookies are allowed
- The banner tells returning visitors why they're being asked again, in the same way it already does when the cookie policy changes

### SP-1431 Visitors can't withdraw consent

A customer reported that a visitor turned Marketing off in the banner and saved, but after reloading the page Marketing was back on.

### SP-1440 Tidy up the cookie banner

The banner works but looks unfinished. Give it a clean, minimal design that you'd be happy to see on a customer's site. Keep the change small and don't add any new dependencies.

## Ground rules

- Keep your changes focused on these three tickets
- Please don't fork this repo or open a pull request against it. Forks are listed on this repo's page, so the next candidate would see your solution.
- If something in the code looks wrong but is outside the tickets, note it rather than fixing it

## How to submit

Please read this section carefully. Submissions that don't follow it won't be reviewed.

1. **Push your work to the default branch of your own GitHub repo** and send the link to james@secureprivacy.ai. It can be public or private. If it's private, add james@secureprivacy.ai as a collaborator (GitHub's invite box accepts an email address). To keep your commit history, clone this repo, create an empty repo on your own account, then run

   ```bash
   git remote set-url origin https://github.com/<you>/<your-repo>.git
   git push -u origin main
   ```

2. Add a short `NOTES.md` to the root of your repo covering what you changed and why, any assumptions you made, anything you noticed but left alone, and how you used AI
3. **Record a video of 10 minutes or less** and put the link in `NOTES.md`. Use any video provider you like (Loom, Cap, an unlisted YouTube video and so on). Your camera must be on with your face visible for the whole recording. A video that runs over 10 minutes or doesn't show your face is an automatic fail. In the video, please
   - walk us through your changes and the main decision you made
   - describe how you used AI while working on it
   - tell us what you deliberately didn't do, and why
   - run the tests and show them passing
4. Optional, but we'd love to see it. Add your AI chat or session transcript to the repo.
