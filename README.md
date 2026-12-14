# MobileHomes

A web app for the office of a mobile home park. It replaces one big spreadsheet, the paper
folders and the paper notes with a single place to find who lives where, and since when.

**[Try the live demo](https://mobilehomes-demo.onrender.com)**: no account needed, choose one
of the two buttons. It runs on a free server, so the first visit can take about a minute.
The app is in Dutch, the language of the office. All data in the demo and in the pictures
below is made up.

![Overview of the lots as numbered tiles; empty lots have a dashed yellow outline](docs/images/lots.png)
*All lots ("standplaatsen") at a glance. A dashed yellow outline means the lot is empty.*

![Page of one lot with its current residents, documents and earlier occupants](docs/images/lot.png)
*One lot: current residents, documents, and a timeline of earlier occupants.*

![Logbook with notes and their status](docs/images/logbook.png)
*The logbook: calls, visits and complaints, each with a status and follow-ups.*

<p>
  <img src="docs/images/phone-lots.png" width="260" alt="The lots on a phone">
  <img src="docs/images/phone-logbook.png" width="260" alt="The logbook on a phone">
</p>

*The same pages on a phone.*

## What it does

- **Lots** and **residents**, including partners who own a home together
- **Occupancy history**: who lived on a lot and when, kept when a home changes hands
- **Documents**: scanned contracts, ID copies, letters and photos per lot
- **Logbook**: notes about visits, calls and complaints, with follow-ups and a status
- **Spreadsheet import**, with a preview before anything is saved

Three roles: **Owner** and **Staff** can do everything; a **Helper** can write notes
and read everything else, except confidential documents. One installation serves one park.

## Interesting in the code

- **Layers that stay apart.** The [domain](src/MobileHomes.Domain) has no dependencies, and
  the application layer does not know about EF Core or HTTP.
- **Permissions that cannot be forgotten.** Every endpoint needs a policy, and
  [a test](tests/MobileHomes.Tests/Api/EndpointAuthorizationTests.cs) builds the real app
  and fails when one is missing.
- **History instead of overwriting.** A new owner closes the old
  [occupancy](src/MobileHomes.Domain/Lots) and starts a new one; notes are voided, not deleted.
- **A demo that cleans up after itself.** It
  [resets](src/MobileHomes.Infrastructure/Demo/DemoReset.cs) at every start, and refuses to
  run on a database that is not a demo.
- **Decisions written down.** Each feature has a short plan in
  [docs/features](docs/features), and [ARCHITECTURE.md](docs/ARCHITECTURE.md) explains the model.

Built with the help of [Claude Code](https://claude.com/claude-code).

## Stack

| Part | Technology |
|---|---|
| API | .NET 11, C# 15, ASP.NET Core minimal APIs |
| Database | PostgreSQL via EF Core (Npgsql) |
| Auth | ASP.NET Core Identity, cookie login |
| Frontend | React + TypeScript (Vite), in `src/MobileHomes.Web` |
| Tests | xUnit with in-memory fakes (no database needed) |

The backend follows Clean Architecture: `Domain` ← `Application` ← `Infrastructure` /
`Api`. See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download)
- Node.js 22 or newer (with npm)
- PostgreSQL. Either Docker (`setup.sh` starts a container), or a local server such
  as [Postgres.app](https://postgresapp.com/)
- `jq` (used by a Claude Code hook in this repo)

## Getting started

```bash
# 1. Install tools and packages, set the local connection string, build and test
./setup.sh
```

`setup.sh` can be run again safely. It stores the connection string in
[user secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets), never in
`appsettings.json`:

```
Host=localhost;Port=5432;Database=mobilehomes;Username=mobilehomes;Password=mobilehomes
```

> **Local development only.** This default password is public, so the database must
> only be reachable from your own machine: the Docker container is bound to
> `127.0.0.1`, and Postgres.app listens on localhost by default. To use your own
> password, run `MOBILEHOMES_DEV_DB_PASSWORD=... ./setup.sh` before the container and
> user secret exist. Production uses its own generated password, set through the
> `ConnectionStrings__Default` environment variable, never in the repo.

Without Docker, create that login and database once yourself (use your own password
here if you set one):

```bash
psql -h localhost -d postgres -c "CREATE ROLE mobilehomes LOGIN PASSWORD 'mobilehomes' CREATEDB;"
psql -h localhost -d postgres -c "CREATE DATABASE mobilehomes OWNER mobilehomes;"
```

Then:

```bash
# 2. Create or update the database schema
dotnet ef database update --project src/MobileHomes.Infrastructure --startup-project src/MobileHomes.Api

# 3. Create the first Owner account (asks for a password, at least 12 characters)
dotnet run --project src/MobileHomes.Api -- create-owner you@example.com "Your Name"

# 4. Run the API (http://localhost:5165)
dotnet run --project src/MobileHomes.Api

# 5. In a second terminal: run the frontend (proxies /api to the API)
cd src/MobileHomes.Web
npm ci        # already done by setup.sh; installs exactly what package-lock.json lists
npm run dev
```

Open the address Vite prints (usually http://localhost:5173) and log in with the
Owner account. Further accounts are created in the app under **Gebruikers**.

## Common commands

| Task | Command |
|---|---|
| Build | `dotnet build` |
| Test | `dotnet test` |
| Run API | `dotnet run --project src/MobileHomes.Api` |
| Run frontend | `cd src/MobileHomes.Web && npm run dev` |
| Build frontend | `cd src/MobileHomes.Web && npm run build` |
| Lint frontend | `cd src/MobileHomes.Web && npm run lint` |
| Apply migrations | `dotnet ef database update --project src/MobileHomes.Infrastructure --startup-project src/MobileHomes.Api` |
| Add a migration | `dotnet ef migrations add <Name> --project src/MobileHomes.Infrastructure --startup-project src/MobileHomes.Api` |

## Configuration

| Setting | Default | Meaning |
|---|---|---|
| `ConnectionStrings:Default` | none (required) | PostgreSQL connection string. Use user secrets locally, an environment variable (`ConnectionStrings__Default`) on a server |
| `FileStorage:RootPath` | `App_Data/files` under the API project | Folder for uploaded documents. Kept out of git and never served directly |
| `Documents:MaxFileSizeMb` | `20` | Largest file that can be uploaded |

Uploaded files are not stored in the database. Back up the `FileStorage:RootPath`
folder together with the database.

## Project layout

```
src/
  MobileHomes.Domain/          entities and business rules, no dependencies
  MobileHomes.Application/     use-case services, DTOs, interfaces
  MobileHomes.Infrastructure/  EF Core, Identity, migrations, file storage
  MobileHomes.Api/             HTTP endpoints, auth, wiring
  MobileHomes.Web/             React frontend (Dutch UI texts in src/texts/nl.ts)
tests/
  MobileHomes.Tests/           domain, service and endpoint-authorization tests
docs/
  SPEC.md                      what the app does and why
  ARCHITECTURE.md              domain model, layers, decisions
  DEMO.md                      the free online demo: setup and use
  features/                    one plan per feature, written before building it
```

## Contributing

- Read [docs/SPEC.md](docs/SPEC.md) and [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)
  before adding a feature, and write a short plan in `docs/features/` first.
- Work on a branch, one feature at a time, with tests.
- Every endpoint needs an authorization policy; `EndpointAuthorizationTests` checks this.
- Error codes and UI texts go in `src/MobileHomes.Web/src/texts/nl.ts`, not inline.
- Tests use in-memory fakes, so check new database queries once against PostgreSQL.
- Ask before adding a NuGet or npm package.

[CLAUDE.md](CLAUDE.md) has the same rules in more detail.

## Status

Built: lots, residents and occupancy history; login and roles; the logbook; documents; the
spreadsheet import; the online demo.
Still to do for the first version: hosting for a real park (HTTPS, backups). Until then the
API does not serve the built frontend, so run both as described above.
