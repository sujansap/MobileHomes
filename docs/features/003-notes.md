# 003 – Notes (logbook)

Status: implemented (2026-12-11)

## Goal
Replace the paper notes at the office with a searchable logbook. Anyone working in
the park can write down a visit, call, complaint or message, link it to a lot and/or
resident, and follow it up until it is resolved. Nothing disappears: notes can be
corrected or marked void, never deleted.

## Behaviour

### A note
- **Date of contact** (`OccurredAt`): defaults to now; may be set earlier (to enter a
  visit from yesterday or old paper notes), not in the future.
- **Lot** (optional) and **resident** (optional). No lot = about the park in general.
  The resident does not have to live on the lot now (e.g. a former occupant).
- **Category** (required): pick an existing one or type a new name; new categories
  are created on the fly (case-insensitive: "Klacht" and "klacht" are the same).
- **Text** (required, up to 4000 characters).
- **Status** (optional): none = informational; or Open, In behandeling (In progress),
  Afgehandeld (Resolved).
- Always recorded: author and the real time of saving.

### Follow-ups
- Under each note: follow-up entries with time, author, optional text and optional
  status change ("Status: Open → Afgehandeld"). At least one of text or status
  change is required.
- **Status only changes through a follow-up** (or when creating the note), so every
  status change is visible in the history with who and when.
- A note without status can get one through a follow-up; once it has a status it
  cannot go back to "none".

### Editing and voiding
- The **author** and **Owner/Staff** can edit a note's date, lot, resident, category
  and text. The note then shows "bewerkt door X op …" (last edit only; the previous
  text is not kept in this feature).
- **Nobody can delete a note.** Owner/Staff can mark a note **vervallen** (void)
  with a reason; a void note is read-only (no edits, no follow-ups) and hidden from
  lists unless "toon vervallen" is ticked.

### Who can do what
| Action | Owner | Staff | Helper |
|---|---|---|---|
| Read notes | ✓ | ✓ | ✓ |
| Write a note, create a category while writing | ✓ | ✓ | ✓ |
| Add a follow-up / change status | ✓ | ✓ | ✓ |
| Edit a note | any | any | own only |
| Void a note | ✓ | ✓ | – |
| Rename or hide a category | ✓ | ✓ | – |

Hidden categories cannot be picked for new notes but stay visible on old notes.

### Screens
- **Logboek** (new menu item): list of notes, newest date of contact first, paged.
  Filters: search text, lot number, category, status (incl. "open punten" = Open or
  In behandeling), date from/to, "alleen algemeen" (no lot), "toon vervallen".
  Each row: date, lot, resident, category, status, first line of text, author,
  number of follow-ups.
- **Notitie**: the note with all follow-ups; add a follow-up (text and/or new
  status); edit; void (Owner/Staff).
- **Nieuwe notitie** form; started from the logbook, a lot page or a resident page,
  where lot/resident are filled in already.
- **Lot page** and **resident page** get a "Notities" section with their notes
  (newest first) and "Notitie toevoegen".
- **Categorieën** (Owner/Staff, from the logbook page): rename, hide/show.

## Data changes
Migration `AddNotes`:

| Table | Columns |
|---|---|
| `NoteCategories` | `Id`, `Name` (100), `NormalizedName` (unique), `IsActive` |
| `Notes` | `Id`, `OccurredAt`, `CreatedAt`, `AuthorUserId` (FK users), `LotId` (FK, null), `ResidentId` (FK, null), `CategoryId` (FK), `Text` (4000), `Status` (text, null), `EditedAt`, `EditedByUserId`, `VoidedAt`, `VoidedByUserId`, `VoidReason` (500) |
| `NoteFollowUps` | owned by `Notes`: `Id`, `NoteId`, `CreatedAt`, `AuthorUserId`, `Text` (4000, null), `OldStatus`, `NewStatus` (null) |

- Indexes on `Notes(OccurredAt)`, `(LotId)`, `(ResidentId)`, `(Status)`.
- Foreign keys use `RESTRICT`: lots with notes cannot be deleted (the existing
  "never occupied" delete rule gets "and has no notes"); users are never deleted.
- Timestamps are `timestamptz`; the UI shows them in Dutch local time.

## Domain
- `Note` aggregate: `Create(...)`, `Edit(...)`, `AddFollowUp(text, newStatus, by, at)`,
  `Void(reason, by, at)`; rules: text required and ≤ 4000, date not in the future,
  status cannot return to none, void notes are read-only.
- `NoteFollowUp` (owned), `NoteStatus` enum, `NoteCategory` (`Rename`, `Hide`,
  `Show`).

## Application
- `NoteService`: search, get, create, edit (author or Owner/Staff), add follow-up,
  void; resolves lot number → lot, checks resident and category exist; creates a
  category from a new name.
- `NoteCategoryService`: list, create, rename, hide/show.
- `ICurrentUser` gets the user's **role** (to allow editing others' notes).
- `IIdentityService` gets `GetDisplayNamesAsync(ids)` to show author names.
- `IClock` (current time) is introduced so tests control "now".

## Endpoints
| Method | Path | Policy | Purpose |
|---|---|---|---|
| GET | `/api/notes?search=&lot=&residentId=&categoryId=&status=&from=&to=&general=&includeVoided=&page=` | CanRead | List (`status=OpenItems` = Open or In progress) |
| GET | `/api/notes/{id}` | CanRead | Note with follow-ups |
| POST | `/api/notes` | CanWriteNotes | `{ occurredAt?, lotNumber?, residentId?, categoryId? or newCategoryName?, text, status? }` |
| PUT | `/api/notes/{id}` | CanWriteNotes | Edit (service checks author or Owner/Staff) |
| POST | `/api/notes/{id}/follow-ups` | CanWriteNotes | `{ text?, status? }` |
| POST | `/api/notes/{id}/void` | CanEdit | `{ reason }` |
| GET | `/api/note-categories?includeHidden=` | CanRead | Categories |
| POST | `/api/note-categories` | CanWriteNotes | `{ name }` (returns existing if the name exists) |
| PUT | `/api/note-categories/{id}` | CanEdit | `{ name, isActive }` |

New policy **`CanWriteNotes`** = Owner, Staff, Helper (password not temporary).
New error codes (translated in `nl.ts`): `note.text_required`, `note.text_too_long`,
`note.date_in_future`, `note.follow_up_empty`,
`note.void`, `note.void_reason_required`, `note.not_found`, `note.edit_forbidden`,
`category.name_required`, `category.name_taken`, `category.not_found`,
`category.hidden`, `lot.has_notes`.

## Tests
Domain (`Note`, `NoteCategory`):
- create: text required/trimmed/≤ 4000; date not in the future (earlier is fine)
- follow-up: needs text or status; records old → new status
- edit records editor and time; void requires a reason; void note rejects edit and
  follow-up
- category rename/hide; empty name rejected

Application (`NoteService`, `NoteCategoryService`, fakes):
- create with lot number, resident and existing category; unknown lot/resident/
  category → not found; hidden category rejected
- new category name reuses an existing one case-insensitively, otherwise creates it
- Helper edits own note, cannot edit another's (`note.edit_forbidden`); Staff can
- Helper can add a follow-up with status change on another's note
- search filters: lot, general only, category, status and OpenItems, date range,
  text, voided hidden by default; newest first; paging
- author and editor display names resolved
- deleting a lot that has notes → conflict

Api: `EndpointAuthorizationTests` extended: notes GET → CanRead, POST/PUT and
follow-ups → CanWriteNotes, void → CanEdit, categories rename → CanEdit.

Manual check against PostgreSQL: create notes as Owner and Helper, follow-ups with
status change, edit rights, void, filters (incl. text search and date range), notes on
lot and resident pages. Frontend: build and lint.

## Decisions during implementation
- `note.status_cannot_clear` was dropped: in a follow-up an empty status means "no
  change", so a status cannot be cleared by accident. Choosing the current status
  again also counts as no change.
- Typing a new category name that matches a hidden category shows that category
  again instead of failing.
- Note times are stored in UTC; the list filters convert `from`/`to` to UTC (`to` is
  exclusive). The SPA works in local time.
- Lots with notes cannot be deleted (`lot.has_notes`), checked after `lot.has_history`.
- The manual PostgreSQL check ran on a scratch database (dropped afterwards), so the
  real accounts were not touched. The real database only received the `AddNotes`
  migration.

## Not in this feature
Assigning notes to people (the model allows a nullable `AssignedToUserId` later),
photos/attachments on notes, edit history of the note text, notifications, export.

## Branch
`feature/003-notes` from `main`.
