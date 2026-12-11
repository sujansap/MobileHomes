# 004 – Documents

Status: implemented (2026-12-11)

## Goal
Replace the paper folder per lot with scanned documents in the app: contracts, ID
copies, letters and photos, uploaded to a lot and optionally linked to a resident,
viewable and downloadable from anywhere. ID copies and other sensitive documents are
hidden from the Helper.

## Behaviour

### A document
- Belongs to one **lot** (required), the same as the paper folder.
- Optionally linked to a **resident**. The picker shows the lot's current and past
  residents.
- **Type** (required): pick an existing one or type a new name; new types are created
  on the fly, case-insensitively (like note categories).
- **Date** of the document (optional, e.g. the date a contract was signed) and a
  **description** (optional, up to 1000 characters).
- **File**: PDF, JPEG or PNG, at most 20 MB (configurable). The file type is checked
  from the file's first bytes, not only from its name or the browser's content type.
- Always recorded: original file name, size, who uploaded it and when.

### Uploading
- Owner/Staff upload from the lot page. Several files can be chosen at once; each
  becomes its own document with the same type, date, resident and description (the
  SPA sends them one by one, so one bad file does not block the others).
- On a phone the file picker offers the camera, so a letter can be photographed at the
  counter.

### Filter by owner (lot page)
- Above the list a dropdown "Toon documenten van". It has one option for the current
  owners (the default), one for each earlier owner period (newest first), plus
  "Zonder bewoner" and "Alle documenten". An empty lot defaults to "Alle documenten".
- A period shows documents linked to any of its residents. Documents without a
  resident only appear under "Zonder bewoner" and "Alle documenten".
- The filter runs in the browser on the loaded list (no API change). A line
  "3 van 8 documenten" shows when the filter hides some.

### Viewing, editing, deleting
- **Bekijken** opens the file in a new tab (PDFs and images display in the browser);
  **Downloaden** saves it under its original name.
- Owner/Staff can change type, date, description, resident and lot (for a document
  filed on the wrong lot). The file itself cannot be replaced: delete and upload
  again.
- Owner/Staff can **delete** a document, after a confirmation. This removes the record
  and the file. There is no automatic retention rule in this feature.
- A lot with documents cannot be deleted (`lot.has_documents`).

### Confidential types
- A document type can be marked **vertrouwelijk** (confidential), e.g. "ID-kopie".
- The Helper does not see documents of a confidential type in any list. Opening or
  downloading one returns 404 (not 403, so the Helper cannot tell that it exists).
- Owner/Staff see a lock icon next to confidential documents.

### Document types
- Owner/Staff manage types on a small page "Documenttypes" (linked from the documents
  section): rename, hide/show, mark confidential or not. Hidden types cannot be chosen
  for new documents; existing documents keep them. Typing a hidden type's name as a
  new type shows it again (same as note categories).

### Who can do what
| | Owner/Staff | Helper |
|---|---|---|
| List, view, download (non-confidential) | ✓ | ✓ |
| List, view, download (confidential) | ✓ | – (hidden, 404) |
| Upload, edit, delete | ✓ | – |
| Manage document types | ✓ | – |

### Screens
- **Lot page**: section "Documenten". It lists the type (with a lock when
  confidential), date, description, resident, file name and size, and who uploaded it
  and when, newest first. Each document has Bekijken/Downloaden. Owner/Staff also get
  Bewerken and Verwijderen, plus an upload form at the top of the section.
- **Resident page**: section "Documenten" with the documents linked to the resident,
  on whatever lot, read-only with view/download; it links to the lot.
- **Documenttypes page** (`/documenttypes`, Owner/Staff).
- All texts in `nl.ts`.

## Data changes
- New domain entities in `Domain/Documents`, matching the existing class diagram plus
  the confidential flag:
  - `DocumentType`: Id, Name (≤ 100), NormalizedName, IsActive, IsConfidential;
    Rename/Hide/Show/SetConfidential.
  - `Document`: Id, LotId, ResidentId?, DocumentTypeId, FileName (≤ 255, path parts
    stripped), ContentType, SizeBytes, StorageKey, DocumentDate?, Description?,
    UploadedAt, UploadedByUserId. Has `Update(…)`.
- Tables:
  - `DocumentTypes`: unique index on `NormalizedName`.
  - `Documents`: FKs to `Lots`, `Residents`, `DocumentTypes` and users, all
    `RESTRICT`; indexes on `LotId` and `ResidentId`; unique `StorageKey`.
- Migration `AddDocuments`. It only creates tables.
- **Files are not in the database.** New `IFileStorage` in Application (`SaveAsync`,
  `OpenReadAsync`, `DeleteAsync`). It is implemented by `LocalFileStorage` in
  Infrastructure, which writes to a folder from config `FileStorage:RootPath`
  (default `App_Data/files` next to the API, outside anything served statically).
  The storage key is a new Guid, never the user's file name, so a file name cannot
  escape the folder. `App_Data/` goes into `.gitignore`.
- Config `Documents:MaxFileSizeMb` (default 20); the request size limit on the upload
  endpoint follows it.

## Application
- `DocumentService`:
  - `ListForLot` and `ListForResident`: confidential documents are filtered out when
    the current role is Helper.
  - `Upload` (type check by magic bytes, size check): saves the file first, then the
    record; if saving the record fails, the file is deleted again.
  - `Update`.
  - `Delete`: removes the record, then the file. A failed file delete is logged and
    leaves an orphan file, never a record without a file.
  - `OpenFile`: returns stream, content type and name; Helper + confidential →
    not found.
- `DocumentTypeService`: List, Create (find-or-add), Update (rename, hide/show,
  confidential).
- `LotService.DeleteAsync`: `lot.has_documents`.

## Endpoints
| Method | Path | Policy |
|---|---|---|
| GET | `/api/lots/{number}/documents` | CanRead |
| POST | `/api/lots/{number}/documents` (multipart: file, typeId or newTypeName, date, description, residentId) | CanEdit |
| GET | `/api/residents/{id}/documents` | CanRead |
| GET | `/api/documents/{id}/file?download=true\|false` | CanRead |
| PUT | `/api/documents/{id}` | CanEdit |
| DELETE | `/api/documents/{id}` | CanEdit |
| GET | `/api/document-types` | CanRead |
| POST | `/api/document-types` | CanEdit |
| PUT | `/api/document-types/{id}` | CanEdit |

- File responses: the stored (checked) content type,
  `Content-Disposition: inline` or `attachment` with the original name,
  `X-Content-Type-Options: nosniff`, and `Cache-Control: private, no-store`.
- The upload reads the form itself (no `IFormFile` binding, so no antiforgery check is added). It is protected against
  CSRF by the `SameSite=Strict` auth cookie, like the JSON endpoints.
- New error codes, translated in `nl.ts`:
  - documents: `document.not_found`, `document.file_required`,
    `document.file_too_large`, `document.file_type_not_allowed`,
    `document.description_too_long`, `document.file_name_required`;
  - document types: `document_type.required`, `document_type.not_found`,
    `document_type.hidden`, `document_type.name_required`,
    `document_type.name_taken`;
  - lots: `lot.has_documents`.

## Tests
Domain:
- document: file name stripped of paths and ≤ 255, description ≤ 1000, update.
- document type: rename, hide/show, confidential flag, empty name rejected.

Application (fakes plus an in-memory `FakeFileStorage`):
- upload: PDF/JPEG/PNG accepted by content; a renamed `.exe` → `file_type_not_allowed`;
  too large → `file_too_large`; empty → `file_required`; the file is stored and the
  record points to it.
- upload with a new type name reuses an existing type case-insensitively; a hidden type
  is rejected; an unknown lot, resident or type → not found.
- the record fails to save → the file is removed again.
- Helper: confidential documents missing from lot/resident lists; `OpenFile` →
  not found. Owner/Staff see them.
- update (incl. moving to another lot); delete removes the record and the file.
- deleting a lot with documents → `lot.has_documents`.

Api: extend `EndpointAuthorizationTests` with the nine document endpoints.

Manual check against PostgreSQL on a scratch database: upload PDF and photo,
view and download, Helper cannot see a confidential one (list and direct link), edit,
delete (file gone from disk), size limit. Frontend: build and lint.

## Decisions during implementation
- Storage was discussed before building. A local folder is enough for one park
  (roughly 10–50 GB); the choice is revisited with hosting. `IFileStorage` keeps a
  switch to object storage to one new class plus copying the files.
- The Application project has no logging package, so `IFileStorage.DeleteAsync` is
  best effort and `LocalFileStorage` logs failures itself.
- Files are written to a temporary name first and then renamed, so a broken upload
  never looks like a stored file.
- Extra error codes: `document.file_missing` (record exists, file gone: 404) and
  `document_type.name_too_long`. Invalid ids or dates in the upload form give
  `request.invalid`.
- A new type created via `POST /api/document-types` can be confidential at once; a
  type created by typing a new name while uploading starts as not confidential.
- Lists are sorted by upload time, newest first.
- The manual PostgreSQL check ran on a scratch database (dropped afterwards) with a
  1 MB limit. It covered: upload of PDF and JPEG; case-insensitive type reuse; a
  renamed `.exe`; a file just over the limit and one far over the request limit;
  Helper lists and a direct link to a confidential file (404); view and download
  headers; move to another lot; delete (file gone from disk); `lot.has_documents`;
  hidden type rejected; Helper type rename (403). The real database only received
  the `AddDocuments` migration.

## Not in this feature
- Documents not tied to a lot (park-wide).
- A park-wide document search page.
- Replacing a file, version history, previews/thumbnails.
- Retention rules for former residents' documents.
- S3/cloud storage (the interface allows it later).
- Virus scanning.

## Branch
`feature/004-documents` from `main`.
