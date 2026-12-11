# MobileHomes

Web app for the office of a mobile home park: lots, residents, occupancy history,
documents and a notes logbook. .NET 11, C# 15, ASP.NET Core Web API, PostgreSQL
(EF Core), React + TypeScript (Vite). UI in Dutch.

## Commands
- Setup: `./setup.sh`
- Build: `dotnet build`
- Test: `dotnet test`
- Run API: `dotnet run --project src/MobileHomes.Api`
- First Owner account: `dotnet run --project src/MobileHomes.Api -- create-owner <email> "<name>"`
- Run frontend: `cd src/MobileHomes.Web && npm run dev` (proxies `/api` to the API)
- Build frontend: `cd src/MobileHomes.Web && npm run build`
- Migration: `dotnet ef migrations add <Name> --project src/MobileHomes.Infrastructure --startup-project src/MobileHomes.Api`

## Structure
Clean Architecture. Api -> Application + Infrastructure; Infrastructure -> Application -> Domain.
- Domain has no external dependencies.
- Application defines interfaces (repositories, `IUnitOfWork`, `IFileStorage`,
  `ICurrentUser`, `IClock`); Infrastructure implements them. Application never
  references EF Core or Identity.
- Web (`src/MobileHomes.Web`) talks to the API over HTTP only: `src/api.ts` (typed
  client), `src/pages/`, `src/components/`, `src/hooks.ts`, `src/texts/nl.ts`.
  Lint: `npm run lint` (oxlint).
See docs/ARCHITECTURE.md for the domain model and decisions.

## Rules
- Read docs/SPEC.md and docs/ARCHITECTURE.md before adding a feature.
- Plan first, one feature at a time, with tests.
- Ask before adding a NuGet or npm package.
- Update the docs when the design changes.
- Tests use in-memory fake repositories, not a database. Fakes run LINQ in memory,
  so check every new query once against PostgreSQL (run the API).
- Errors: throw `DomainException`/`NotFoundException`/`ConflictException`/
  `ValidationException` with a code; add the Dutch text for each new code to
  `errors` in `texts/nl.ts`.
- UI texts are Dutch and live in one texts file in the SPA, not inline.
- Uploaded files go through `IFileStorage`, never into the database; downloads
  only through authorized API endpoints.
- Every endpoint gets a policy from `Policies` (`CanRead` for GET, `CanEdit` for
  changes; see ARCHITECTURE.md). `EndpointAuthorizationTests` must be updated for new
  endpoint groups. Hide UI actions with `useCanEdit()`.
- Secrets (connection strings) in user secrets or environment variables, never in appsettings.
