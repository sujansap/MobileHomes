# 006 – Online demo

Status: implemented (2026-12-13), online at
https://mobilehomes-demo.onrender.com (Render and Neon, 2026-12-13)

The demo password, the filled-in email and uploads described here were replaced in
[008](008-demo-buttons.md).

## Goal
A free, always reachable demo. Someone gets a link by email, opens it whenever they
like and tries the app with made-up data. This is not the hosting for the real park;
that stays a separate feature.

## How it is hosted
| Part | Where | Sleeps? |
|---|---|---|
| Website (the built SPA) | Render static site | No |
| API | Render free web service (Docker), Frankfurt | After 15 minutes without visitors; waking takes about a minute |
| Database | Neon free plan, AWS Frankfurt | Yes, wakes by itself |

The static site forwards `/api/*` to the API (a Render "rewrite"). The browser sees
one address, so the `SameSite=Strict` login cookie keeps working.

## What a visitor sees
1. The page opens at once. While the API wakes up it shows "De demo wordt gestart. Dit
   duurt ongeveer een minuut." and continues by itself when the API answers. After
   three minutes it shows an error with a retry button.
2. The login page, with the demo email address filled in. The password is in the email
   you send, not on the page, so people who find the address by chance cannot get in.
3. A bar on every page: "Demo: voer geen echte gegevens in. Alles wordt regelmatig
   gewist."

Visitors who are in at the same time share the same data.

## Demo mode (`Demo:Enabled=true`)
- **Reset at every start:** the API applies migrations, empties the database and the
  documents folder, and adds the demo data, before it accepts requests. So the demo is
  clean again after each sleep.
- **Safety:** because a reset deletes everything, the API refuses to start in demo mode
  unless the database name ends in `_demo`. Demo mode is off by default.
- **Accounts:** an Owner (`eigenaar@demo.example`) and a Helper (`hulp@demo.example`),
  both with the password from `Demo:Password` (a Render secret, never in the repo).
- **Switched off:** managing users and changing passwords (403 `demo.disabled`), so a
  visitor cannot lock out the next one. Wrong passwords do not lock the demo accounts.
  Login attempts are limited per minute instead.
- **Uploads:** allowed, at most 2 MB per file.

**Demo data**, all invented: about 40 lots (some empty, owned, rented and unknown
ground), residents including partners, a lot with earlier owners, notes with
follow-ups in every status, and a few small PDFs, one of a confidential type. Dates
are relative to today, so the demo never looks old. Email addresses use `.example`.

## Code changes
- **Api:** `GET /api/health` (anonymous, returns only "ok"); demo start-up; the
  `demo.disabled` check; login rate limit in demo mode.
- **Infrastructure:** `DemoReset`, the only code that empties tables, with the
  database-name check inside it.
- **Application:** `DemoSeeder`, which creates the data through the existing services
  and domain rules.
- **Web:** the waiting screen, the demo bar and the filled-in email, only in a build
  with `VITE_DEMO=true`.
- **Deployment:** `Dockerfile`, `.dockerignore` and `render.yaml`.
- **Docs:** `docs/DEMO.md`, with the steps below and how to change the password or take
  the demo offline.
- No migration and no new packages.

## Your steps (about 20 minutes, guided by `docs/DEMO.md`)
1. Create a free Neon account and a project in Frankfurt with a database named
   `mobilehomes_demo`.
2. Create a free Render account and give it access to this GitHub repository.
3. Let Render read `render.yaml`, and fill in two secrets: the Neon connection string
   and a demo password.
4. Open the link and log in.

After that, Render updates the demo whenever something is merged into `main`.

## Tests
- Demo mode refuses a database whose name does not end in `_demo`.
- Reset, then seed, twice: same result, nothing left over, and data added by a visitor
  is gone.
- User management and password change return `demo.disabled` in demo mode and work
  normally outside it.
- `EndpointAuthorizationTests`: only login and health are anonymous.
- Manual: the whole demo against a temporary PostgreSQL server; waiting screen with the
  API stopped and then started; frontend build and lint.
- **After deployment:** login, upload and waking up on the real link. Docker is not
  installed on this Mac, so the image is built for the first time by Render.

## Decisions during implementation
- The reset also empties the documents folder, so demo mode ignores
  `FileStorage:RootPath` and always uses its own folder in the temp directory.
  `DemoReset` checks that folder name as well as the database name.
- `DemoSeeder` uses the domain classes and repositories directly, not the services:
  the services always use the current time and user, and the demo needs older dates.
- The login limit is 30 per minute for all visitors together (`demo.too_many_logins`).
- The waiting screen also returns when the server falls asleep while a page is open.
- The demo asks search engines not to list it.
- Checked with the production build, a temporary PostgreSQL server and headless Chrome:
  waiting and continuing, both accounts, confidential documents hidden from the Helper,
  visitor data gone after a restart, a normal database refused.
- Checked on the live site (2026-12-13): the Docker image builds, the API starts on the
  Neon database, the website reaches the API, direct links open, and data without login
  is refused (401). Both logins were checked with feature 008. Not recorded yet: waking
  up after 15 idle minutes on the live site.

## Limits to know about
- Free plans can change or stop, and have monthly limits. If a limit is reached, the
  demo is down until the next month.
- The first visitor after a quiet period waits about a minute.
- Never put real residents in the demo.

## Not in this feature
- Hosting for the real park: own server, backups, two-step login.
- A separate demo per visitor, an own domain name, visitor statistics.

## Branch
`feature/006-online-demo` from `main`.
