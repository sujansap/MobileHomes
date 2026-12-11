# 001 – Lots, residents and occupancy history

Status: implemented (2026-12-11)

## Goal
Replace the core of the spreadsheet: every lot in the park, who lives on it now,
who lived on it before, and the residents' contact details. Office users can find
a lot or resident quickly, register a change of owner, and see the history.

Login is **not** part of this feature (that is 002). Until 002 is done the app runs
only on a developer machine and is not deployed.

## Behaviour

### Lots
- A lot has a **number**: a whole number > 0, unique (e.g. 446).
- Lots are created one at a time, or as a **range** (e.g. 1–900) for the initial
  setup. A range creates the missing numbers and skips existing ones; the response
  says how many were created and skipped.
- A lot can be deleted only if it never had an occupancy (to fix typos).
- Lot list: number, status (Bewoond / Leeg), ground tenure of the current
  occupancy, current residents' names. Sorted by number. Search by lot number or
  resident name; filter on status and tenure. Paged (50 per page).
- Lot detail: current occupancy (residents, tenure, start date) and the history of
  previous occupancies, newest first.

### Occupancy
- A lot has **at most one current occupancy** (no end date). No current
  occupancy = empty lot.
- **New occupant(s)** (change of owner, or first occupant of an empty lot):
  start date, ground tenure (Eigen grond / Huur grond), and one or more residents,
  each either an existing resident or a new one entered in the same form.
  If the lot is occupied, the current occupancy is ended on the new start date.
  The start date may not be before the current occupancy's start date.
- **End occupancy** (lot becomes empty): end date ≥ start date.
- **Change ground tenure** of the current occupancy (correction, or the resident
  bought the ground). History of tenure changes is not kept in this feature.
- **Add or remove a resident** on the current occupancy (partner moves in or out).
  An occupancy always keeps at least one resident, and a resident appears at most
  once in it.
- Past occupancies are read-only.
- A resident may be on more than one current occupancy (owns two homes).

### Residents
- Fields: first name and last name (**required**); optional: email, phone numbers
  (any number, each with an optional label such as "mobiel" or "partner"),
  address (street, house number, postal code, city, country), preferred language,
  billing preference (Online / Post), remarks (free text, up to 4000 characters).
- Email must be a valid address when given.
- Create, edit, view. Resident detail shows the lots they live or lived on.
- Resident list with search by name, email or phone. Paged.
- No delete in this feature (privacy and retention rules are still an open
  question in SPEC.md).

### Screens (Dutch, mobile-friendly)
- **Standplaatsen**: lot list with search and filters; button to add a lot or range.
- **Standplaats {nummer}**: current residents, tenure, history; actions: nieuwe
  bewoner(s), bewoning beëindigen, grondsituatie wijzigen, bewoner
  toevoegen/verwijderen.
- **Bewoners**: resident list with search.
- **Bewoner**: view and edit form, with the lots they are linked to.
- Navigation bar with Standplaatsen and Bewoners; on a phone it collapses.
- All texts in `src/MobileHomes.Web/src/texts/nl.ts`.

## Data changes
First EF Core migration `InitialCreate` (PostgreSQL, EF default naming):

| Table | Columns |
|---|---|
| `Lots` | `Id` (uuid PK), `Number` (int, unique index) |
| `Occupancies` | `Id`, `LotId` (FK), `StartDate` (date), `EndDate` (date, null), `GroundTenure` (text) |
| `OccupancyResidents` | `OccupancyId`, `ResidentId` (composite PK, FKs) |
| `Residents` | `Id`, `FirstName`, `LastName`, `Email`, `Address_*` columns (owned), `PreferredLanguage`, `BillingPreference` (text, null), `Remarks`, `PhoneNumbers` (jsonb, owned collection) |

- Partial unique index on `Occupancies(LotId) WHERE EndDate IS NULL`, so the
  database also enforces one current occupancy per lot.
- Enums stored as text.
- Domain model change: `Lot.Number` is `int` (was `string`) and
  `Resident.BillingPreference` is optional; ARCHITECTURE.md is updated.

## Endpoints
All under `/api`, JSON, enums as strings, errors as ProblemDetails
(400 validation, 404 not found, 409 conflict such as a duplicate number).

| Method | Path | Purpose |
|---|---|---|
| GET | `/lots?search=&status=&tenure=&page=` | Lot list |
| GET | `/lots/{number}` | Lot detail with current occupancy and history |
| POST | `/lots` | Create one lot `{ number }` |
| POST | `/lots/range` | Create range `{ from, to }` |
| DELETE | `/lots/{number}` | Delete a never-occupied lot |
| POST | `/lots/{number}/occupancies` | New occupant(s) `{ startDate, groundTenure, residentIds[], newResidents[] }` |
| POST | `/lots/{number}/occupancy/end` | End current occupancy `{ endDate }` |
| PUT | `/lots/{number}/occupancy/tenure` | Change tenure `{ groundTenure }` |
| POST | `/lots/{number}/occupancy/residents` | Add resident `{ residentId }` or `{ newResident }` |
| DELETE | `/lots/{number}/occupancy/residents/{residentId}` | Remove resident |
| GET | `/residents?search=&page=` | Resident list |
| GET | `/residents/{id}` | Resident detail with linked lots |
| POST | `/residents` | Create resident |
| PUT | `/residents/{id}` | Update resident |

## Code layout
- **Domain**: `Lot` (aggregate root with `StartOccupancy`, `EndOccupancy`,
  `ChangeTenure`, `AddResident`, `RemoveResident`), `Occupancy`, `Resident`,
  `Address`, `PhoneNumber`, enums, `DomainException`.
- **Application**: `LotService`, `ResidentService`, DTOs, input validation,
  `ILotRepository`, `IResidentRepository`, `IUnitOfWork`, `NotFoundException`,
  `ConflictException`.
- **Infrastructure**: `AppDbContext` (plain `DbContext` for now; Identity is added
  in 002), entity configurations, repositories, migration, DI extension
  `AddInfrastructure`.
- **Api**: endpoint groups `LotEndpoints`, `ResidentEndpoints`, exception →
  ProblemDetails mapping. The weather template and `Class1.cs` files are removed.
- **Web**: `react-router` for pages (approved with this feature's scope), a small
  `api.ts` fetch wrapper, Vite proxy `/api` → `http://localhost:5165`, plain CSS.

## Tests
xUnit in `tests/MobileHomes.Tests`; Application tests use in-memory fake
repositories (no database).

Domain (`Lot`):
- starting an occupancy on an empty lot makes it occupied
- starting a new occupancy ends the current one on the new start date
- start date before the current start date is rejected
- an occupancy without residents is rejected
- ending an occupancy: lot becomes empty; end before start rejected; ending an
  empty lot rejected
- adding a resident twice is rejected; removing the last resident is rejected
- past occupancies cannot be changed
- lot number must be > 0

Domain (`Resident`): name required (trimmed); invalid email rejected; remarks
length limit.

Application:
- creating a lot with an existing number → conflict
- range creates missing lots and skips existing; `from > to` and ranges over
  2000 lots rejected
- deleting a lot that had an occupancy → conflict
- new occupancy with a mix of existing and new residents saves both
- unknown resident id → not found
- lot search by number and by resident name; status filter
- resident search by name, email and phone

Manual check: `dotnet ef database update`, run API and `npm run dev`, create lots
1–900, register occupants, change owner, verify the history. Frontend: `npm run
build` and `npm run lint` pass (no frontend test runner yet; adding Vitest would
be a separate npm package request).

## Not in this feature
Login and roles (002), documents, notes, CSV import, meter readings, tenure change
history, deleting residents.

## Decisions during implementation
- UI word for a lot: **standplaats** (confirmed).
- Phone numbers use an EF Core complex collection stored as `jsonb` (owned JSON
  collections are obsolete in EF Core 11). EF requires an `IList` property, so
  `Resident.PhoneNumbers` is a read-only `IList` view over a private list.
- Reads go through `IQueryable` + `IQueryRunner` so services stay free of EF Core and
  can be tested with fakes; see ARCHITECTURE.md.
- Errors carry a code that the SPA translates (`texts/nl.ts`).
- A new occupancy also may not start before the end of the previous one when the
  lot is empty (`occupancy.start_before_previous_end`).
- The API refuses to start outside Development until login exists (002).
- When registering occupants, a new resident is entered with name, email and phone
  only; the full details are edited on the resident page.
