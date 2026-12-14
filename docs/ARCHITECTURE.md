# Architecture

## Overview
- **Backend:** ASP.NET Core Web API (.NET 11, C# 15), Clean Architecture.
- **Frontend:** React + TypeScript single-page app (Vite) in `src/MobileHomes.Web`.
  In production its build is served by the API from `wwwroot`, so app and API share
  one origin.
- **Database:** PostgreSQL via EF Core (Npgsql).
- **Files:** uploaded documents are stored outside the database, behind
  `IFileStorage` (local folder first; S3-compatible storage later if needed).
- **Auth:** ASP.NET Core Identity, cookie login by email. Roles: Owner, Staff, Helper.
- **One installation per park** (single-tenant): each park has its own deployment,
  database and file storage. Park-specific values (name, logo, settings) come from
  configuration, not code.

## Layers
```mermaid
flowchart TD
    Web["MobileHomes.Web (React SPA)"] -- "HTTP /api" --> Api
    Api --> Application
    Api --> Infrastructure
    Infrastructure --> Application
    Application --> Domain
```

| Project | Contains | Depends on |
|---|---|---|
| `MobileHomes.Domain` | Entities, value objects, enums, domain rules. No packages. | nothing |
| `MobileHomes.Application` | Use-case services (`LotService`, `ResidentService`, `UserService`, `NoteService`, `NoteCategoryService`, `DocumentService`, `DocumentTypeService`, `ResidentImportService`), DTOs, validation, CSV import parsing, interfaces: repositories, `IQueryRunner`, `IUnitOfWork`, `IFileStorage`, `ICurrentUser`, `IClock` | Domain |
| `MobileHomes.Infrastructure` | `AppDbContext` (EF Core + Identity), `AppUser` and `IdentityService` (`Identity/`), entity configurations, migrations (`Persistence/Migrations`), repository implementations, `LocalFileStorage` (`Files/`) | Application |
| `MobileHomes.Api` | Minimal API endpoint groups under `/api` (`Endpoints/`), auth endpoints, cookie and policy setup and the `create-owner` command (`Auth/`), exception → ProblemDetails mapping, DI wiring (`AppSetup`), serves the SPA | Application, Infrastructure |
| `MobileHomes.Web` | React pages (`pages/`), components, typed API client (`api.ts`), Dutch UI texts (`texts/nl.ts`) | the API over HTTP |
| `tests/MobileHomes.Tests` | xUnit tests for Domain and Application, with in-memory fake repositories | Domain, Application |

Application depends on repository **interfaces**, not on EF Core, so services are
tested with hand-written fakes and no database:
- Repositories expose `IQueryable<T> Query()` for reads (no tracking) and
  `Get…Async`/`Add`/`Remove` for changes. Services compose LINQ that EF Core can
  translate; `IQueryRunner` executes it (`ToListAsync`, `CountAsync`, `AnyAsync`), so
  Application never calls EF Core extension methods.
- Aggregates reference each other by id only (an occupancy stores resident ids).
- Because fakes run LINQ in memory, a new query must also be checked once against
  PostgreSQL (run the API) to be sure EF Core can translate it.

## Domain model
```mermaid
classDiagram
    class Lot {
        +Guid Id
        +int Number
        +Occupancy? CurrentOccupancy
        +bool IsEmpty
        +bool HasHistory
        +StartOccupancy(date, tenure, residents)
        +EndOccupancy(date)
        +ChangeTenure(tenure)
        +AddResident(residentId)
        +RemoveResident(residentId)
    }
    class Occupancy {
        +Guid Id
        +Guid LotId
        +DateOnly StartDate
        +DateOnly? EndDate
        +GroundTenure GroundTenure
        +bool IsCurrent
        +ResidentIds
    }
    class OccupancyResident {
        +Guid ResidentId
    }
    class Resident {
        +Guid Id
        +string FirstName
        +string LastName
        +string? Email
        +Address Address
        +string? PreferredLanguage
        +BillingPreference? BillingPreference
        +string? Remarks
        +IList~PhoneNumber~ PhoneNumbers
    }
    class PhoneNumber {
        <<value object>>
        +string Number
        +string? Label
    }
    class Address {
        <<value object>>
        +string? Street
        +string? HouseNumber
        +string? PostalCode
        +string? City
        +string? Country
    }
    class Document {
        +Guid Id
        +Guid LotId
        +Guid? ResidentId
        +Guid DocumentTypeId
        +string FileName
        +string ContentType
        +long SizeBytes
        +string StorageKey
        +DateOnly? DocumentDate
        +string? Description
        +DateTimeOffset UploadedAt
        +string UploadedByUserId
        +Create(details, file, uploader, now)$
        +Update(details)
    }
    class DocumentType {
        +Guid Id
        +string Name
        +string NormalizedName
        +bool IsActive
        +bool IsConfidential
        +Rename(name)
        +Hide()
        +Show()
        +SetConfidential(flag)
    }
    class Note {
        +Guid Id
        +DateTimeOffset OccurredAt
        +DateTimeOffset CreatedAt
        +string AuthorUserId
        +Guid? LotId
        +Guid? ResidentId
        +Guid CategoryId
        +string Text
        +NoteStatus? Status
        +DateTimeOffset? EditedAt
        +string? EditedByUserId
        +DateTimeOffset? VoidedAt
        +string? VoidedByUserId
        +string? VoidReason
        +Create(content, status, author, now)$
        +Edit(content, user, now)
        +AddFollowUp(text, newStatus, user, now)
        +Void(reason, user, now)
    }
    class NoteFollowUp {
        +Guid Id
        +DateTimeOffset CreatedAt
        +string AuthorUserId
        +string? Text
        +NoteStatus? OldStatus
        +NoteStatus? NewStatus
    }
    class NoteCategory {
        +Guid Id
        +string Name
        +string NormalizedName
        +bool IsActive
        +Rename(name)
        +Hide()
        +Show()
    }
    class GroundTenure {
        <<enumeration>>
        Owned
        Rented
        Unknown
    }
    class BillingPreference {
        <<enumeration>>
        Online
        Post
    }
    class NoteStatus {
        <<enumeration>>
        Open
        InProgress
        Resolved
    }

    Lot "1" *-- "0..*" Occupancy : history
    Occupancy "1" *-- "1..*" OccupancyResident
    OccupancyResident "0..*" --> "1" Resident : by id
    Resident "1" *-- "0..*" PhoneNumber
    Resident "1" *-- "1" Address
    Lot "1" --> "0..*" Document
    Document "0..*" --> "0..1" Resident
    Document "0..*" --> "1" DocumentType
    Note "1" *-- "0..*" NoteFollowUp : follow-ups
    Note "0..*" --> "0..1" Lot
    Note "0..*" --> "0..1" Resident
    Note "0..*" --> "1" NoteCategory
    Occupancy --> GroundTenure
    Resident --> BillingPreference
    Note --> NoteStatus
```

Notes on the model:
- `Lot` is the aggregate root for occupancy: a lot has at most one current
  occupancy (`EndDate == null`). Changing owner ends the current occupancy and
  starts a new one, so history is kept. A lot without a current occupancy is empty.
- Ground tenure belongs to the occupancy, not the lot: a new owner may own or rent
  the ground differently from the previous one.
- `Note.Status == null` means the note is informational. Assignment (planned later)
  will be an extra nullable `AssignedToUserId`.
- `Note` is the aggregate root for its follow-ups. Notes are never deleted: they can
  be edited (editor and time are kept) or voided with a reason; a void note is
  read-only. A follow-up has text and/or a status change and records old → new.
- `OccurredAt` (date of contact) defaults to now, may be earlier, not later than now
  + 5 minutes. All note times are stored in UTC (Npgsql requires UTC for
  `timestamptz`).
- Users and roles are Identity types in Infrastructure. The domain only stores user
  ids (`AuthorUserId`, `UploadedByUserId`).
- `NoteCategory` and `DocumentType` are created by users as they go (case-insensitive
  names; Owner/Staff rename or hide them).
- A `Document` always belongs to a lot (like the paper folder). Its file lives in
  `IFileStorage` under a generated `StorageKey`; only the metadata is in the database.
  Details can be changed (also the lot); the file cannot be replaced. Documents can be
  deleted by Owner/Staff, record and file together.
- A confidential `DocumentType` hides its documents from the Helper: lists leave them
  out and direct access answers 404.
- `GroundTenure.Unknown` is only set by the spreadsheet import, which has no such
  column. By hand it cannot be chosen (`occupancy.tenure_required`); the lots list
  filters on it so the office can fill it in.
- Only a resident's first and last name are required; everything else may be empty,
  because imported spreadsheet rows can be incomplete.

## Persistence (PostgreSQL)
| Table | Notes |
|---|---|
| `Lots` | unique index on `Number` |
| `Occupancies` | owned by `Lot`; partial unique index `IX_Occupancies_LotId_Current` on `LotId WHERE "EndDate" IS NULL`, so the database enforces one current occupancy per lot |
| `OccupancyResidents` | owned by `Occupancy`; FK to `Residents` with `RESTRICT` |
| `Residents` | `Address_*` columns (EF complex type), `PhoneNumbers` as a `jsonb` array (EF complex collection) |
| `NoteCategories` | unique index on `NormalizedName` (upper case), so names are unique case-insensitively |
| `Notes` | FKs to `Lots`, `Residents`, `NoteCategories` and users with `RESTRICT`; indexes on `OccurredAt` and `Status` |
| `NoteFollowUps` | owned by `Note` |
| `DocumentTypes` | unique index on `NormalizedName` |
| `Documents` | FKs to `Lots`, `Residents`, `DocumentTypes` and users with `RESTRICT`; indexes on `LotId`, `ResidentId`; unique `StorageKey`. No file bytes |

Uploaded files are stored by `LocalFileStorage` in the folder `FileStorage:RootPath`
(default `App_Data/files` under the API's content root; git-ignored, never served
statically), one file per document named by its storage key. Back up this folder
together with the database. `Documents:MaxFileSizeMb` (default 20) limits uploads.
Object storage (S3-compatible) can replace it later by implementing `IFileStorage`.

- Ids are `Guid.CreateVersion7()` generated in the domain (`ValueGeneratedNever`).
- Enums are stored as text.

## Errors
- Domain rules throw `DomainException(code, message)`; Application throws
  `NotFoundException`, `ConflictException`, `ValidationException` with a code.
- The API turns them into ProblemDetails: 400 (domain/validation), 404, 409, with the
  code in the `code` extension. A unique-constraint violation in the database becomes
  409 `conflict.unique`.
- The SPA translates codes with `errorText(code)` from `texts/nl.ts`; the message
  text from the API is for developers only.

## Authentication
- ASP.NET Core Identity (`AppUser : IdentityUser` in Infrastructure with
  `DisplayName`, `IsActive`, `MustChangePassword`, `CreatedAt`, `LastLoginAt`), one
  role per user. Roles are seeded by migration `AddIdentity`.
- Login by email; cookie `MobileHomes.Auth` (`HttpOnly`, `SameSite=Strict`, `Secure`
  outside Development), 14 days sliding when "Ingelogd blijven" is ticked, otherwise
  a session cookie. API calls get 401/403 ProblemDetails, never redirects.
- Passwords ≥ 12 characters, no composition rules. Lockout: 5 failures → 15 minutes.
- Deactivation, role and password changes renew the security stamp; cookies are
  re-validated every minute, so those changes end other sessions within a minute.
- Accounts are created by Owner/Staff with a temporary password
  (`MustChangePassword`); the claim `mh:must_change_password` blocks every policy
  except `LoggedIn` until the user picks their own password.
- The first Owner (or a new one when none is active) is created on the server with
  `dotnet run --project src/MobileHomes.Api -- create-owner <email> "<name>"`.
- Account rules live in `UserService` (Application) over `IIdentityService`;
  `ICurrentUser` gives the logged-in user's id.

## Authorization

| Policy | Roles | Used for |
|---|---|---|
| `LoggedIn` | any logged-in user, also with a temporary password | `/api/auth/me`, `logout`, `change-password` |
| `CanRead` | Owner, Staff, Helper | All GET endpoints, viewing and downloading documents (confidential types: Owner/Staff only, checked in `DocumentService`) |
| `CanWriteNotes` | Owner, Staff, Helper | Creating and editing own notes, follow-ups (incl. status changes), new note categories |
| `CanEdit` | Owner, Staff | Everything else that changes data, user management |

- The fallback policy requires a logged-in user, so an endpoint without a policy is
  never public. Only `POST /api/auth/login` and `GET /api/health` are anonymous.
- `CanRead`, `CanEdit` and the fallback also require that the password is not
  temporary.
- `tests/MobileHomes.Tests/Api/EndpointAuthorizationTests` builds the real endpoint
  table and fails when an endpoint lacks the expected policy.
- The SPA hides actions a role cannot use (`useCanEdit()`); the API enforces it.

## UI design
One stylesheet, `src/index.css`, with the colours, text sizes and spacing as CSS variables
at the top. Use those variables and the existing classes instead of new values.
- **Yellow means "needs attention"** (empty lot, open note, blocked account) and nothing
  else; finished or inactive things are grey. Colour always comes with a word.
- Buttons: at most one `primary` per screen or form, normal, quiet (`link`) and `danger`.
- The font (Figtree, OFL) is served from `src/fonts`, so the browser asks nothing of
  Google. Icons are inline SVG in `components/Icon.tsx`; no icon or CSS package.
- Below 800 px the side menu becomes a bar at the top; below 640 px tables become blocks.

## Main flows
**Change of owner on a lot**
1. Staff opens the lot and chooses "Nieuwe bewoner(s)": start date, ground, and
   existing and/or new residents.
2. `LotService.StartOccupancyAsync` checks the existing residents exist, creates the
   new ones, and calls `Lot.StartOccupancy`, which ends the current occupancy on the
   new start date.
3. Saved in one unit of work; the old occupancy stays in the history.

**Upload a document**
1. The SPA posts one multipart form per file to `POST /api/lots/{number}/documents`
   (`CanEdit`). The endpoint reads the form itself, with a size limit that follows
   `Documents:MaxFileSizeMb`.
2. `DocumentService` checks the size and the file type from its first bytes (PDF,
   JPEG, PNG), checks lot, resident and type (existing or new name), saves the bytes
   through `IFileStorage` (key = generated id, never the file name), then saves the
   `Document` record. If the record cannot be saved, the file is deleted again.
3. Viewing and downloading go through `GET /api/documents/{id}/file` (`CanRead`,
   `nosniff`, `no-store`), never through a public file URL.
4. Deleting removes the record first, then the file; a failed file delete is logged
   and leaves a stray file, never a record without a file. A lot with documents
   cannot be deleted (`lot.has_documents`).

**Write a note**
1. Any role posts to `POST /api/notes` with optional date of contact, optional lot
   number, optional resident, category (existing id or a new name), text and optional
   status.
2. `NoteService` checks lot, resident and category, finds or creates the category
   (case-insensitive; a hidden one with that name is shown again), and sets
   `CreatedAt` and `AuthorUserId` from `IClock` and `ICurrentUser`.
3. Follow-ups (`POST /api/notes/{id}/follow-ups`) are open to every role. Editing is
   allowed for the author and for Owner/Staff (`note.edit_forbidden` otherwise).
   Voiding is `CanEdit` only; void notes are hidden from the list unless asked for.
4. A lot with notes cannot be deleted (`lot.has_notes`).

**Import the spreadsheet (one-off)**
1. Owner/Staff upload the spreadsheet saved as CSV, with one start date, to
   `POST /api/import/residents/preview`. `CsvReader` parses it (no package),
   `ResidentSheet` checks every cell, and `ResidentImportService` reports what would be
   added, errors per row and skipped lots. Nothing is saved.
2. `POST /api/import/residents` gets the same file again (it is never stored), runs the
   same checks and saves lots, residents and occupancies in one transaction.
3. Occupied lots are never changed, so a file can be imported again after fixing it. A
   lot with a faulty row is skipped as a whole.

**Online demo** (`Demo:Enabled`, off by default; see DEMO.md)
1. Before accepting requests, `DemoReset` applies migrations and **deletes all data**,
   and `DemoSeeder` adds made-up data. `DemoReset` refuses a database whose name does
   not end in `_demo`, and demo mode always uses its own temporary documents folder.
2. Visitors log in with a button: `POST /api/auth/demo-login` with a role, no password.
   The endpoint is only registered in demo mode, so the real app does not have it. The
   demo accounts get a random password at every start.
3. Endpoints marked `DisabledInDemo` (account changes, uploads, import) answer 403
   `demo.disabled`. A login limit for all visitors together replaces the account lockout.
4. A website built with `VITE_DEMO=true` shows those buttons, and a waiting screen
   (`DemoGate`) until `/api/health` answers, because the free server sleeps.

## Decisions
- **Architecture: Clean Architecture** (kept from the scaffold). Compared with
  Server/Service/Domain/Data the layers map 1:1 (Api=Server, Application=Service,
  Infrastructure=Data); the difference is that Application defines interfaces and
  Infrastructure implements them, so services are testable without a database and
  storage can be swapped.
- **Database: PostgreSQL** with EF Core (`Npgsql.EntityFrameworkCore.PostgreSQL`).
- **Frontend: React + TypeScript (Vite)**, same origin as the API in production; in
  development the Vite dev server proxies `/api` to `http://localhost:5165`.
  `react-router` for pages; plain CSS (`index.css`), tables become cards on phones.
- **Auth: ASP.NET Core Identity** (`Microsoft.AspNetCore.Identity.EntityFrameworkCore`)
  with cookies, not tokens, because the SPA is same-origin.
- **Tests:** no database package for tests (not approved); Application uses
  repository interfaces and tests use in-memory fakes.
- **Single-tenant:** one installation per park. Multi-tenant (`ParkId`) only if many
  parks join.
- **UI language: Dutch** only for now; all UI texts live in one file in the SPA so
  English, French and German can be added with the tenant portal.
- **Files outside the database**, behind `IFileStorage`.
