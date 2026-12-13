# 005 – Spreadsheet import

Status: implemented (2026-12-13)

## Goal
Move the existing resident spreadsheet into the app in one go: create the residents
and put them on their lots as the current occupants. Nothing is saved before the user
has seen a preview.

## The spreadsheet
One sheet, one row per person, saved from Excel as "CSV UTF-8".

| Column | Goes to |
|---|---|
| `ID` | **Lot number** (required, whole number above 0) |
| `Voornaam *`, `Achternaam *` | First and last name (required) |
| `E-mail` | Email; an invalid address is an error |
| `Telefoonnummer 1`, `2`, `3` | Phone numbers; empty ones are left out |
| `Alle telefoonnummers` | Ignored (repeats the three columns before it) |
| `Straat`, `Huisnummer`, `Postcode`, `Plaats`, `Land` | Address |
| `Voorkeurstaal` | Preferred language |
| `Facturen ontvangen` | Billing preference, see below |
| `Opmerkingen` | Remarks |

**Billing preference:**

| In the sheet | In the app |
|---|---|
| `Per post` | Post |
| empty | Post |
| anything else (`Per e-mail`, `Digitaal (Peppol/Zoomit)`, ...) | Online |

Case and surrounding spaces do not matter. The preview shows how often each value
occurs and what it becomes, so an unexpected value is noticed.

**Partners:** rows with the same `ID` are put on the lot together.

## Not in the spreadsheet
- **Start date:** the user picks one date in the form (default today) for all imported
  occupancies.
- **Ground (owned or rented):** a third value **Onbekend** (`Unknown`) is added. All
  imported occupancies get it, so the app never claims something nobody checked. The
  lots list can filter on it, which gives the office a list to work through with the
  existing "Grond wijzigen". New occupancies entered by hand still choose owned or
  rented.

## Behaviour
1. Owner/Staff open **Importeren** (link on the residents page), choose the CSV file
   and the start date, and click **Controleren**.
2. The preview saves nothing. It shows:
   - how many residents and lots will be added;
   - rows with errors: row number, column and reason;
   - lots that are skipped because they already have occupants;
   - the billing values found and what they become.
3. **Importeren** saves everything in one transaction: all of it or nothing. The same
   checks run again first.

Rules:
- A lot that does not exist is created. An existing empty lot is used.
- A lot that already has occupants is **skipped and reported**, never changed. This
  also makes it safe to import the same file twice.
- If one row of a lot has an error, the whole lot is skipped, so a partner is never
  silently left out. Other lots are still imported. Fix the sheet and import again.
- If the start date is before the end of an earlier occupancy, that lot is skipped
  and reported.
- Every row becomes a new resident. The same name on two lots becomes two residents;
  the preview lists these names as a warning.
- Columns are found by header name, in any order, ignoring case and the `*`. A missing
  required column stops the import. Unknown columns are listed and ignored.
- The separator (`;`, `,` or tab) is detected. Quoted cells with separators or line
  breaks work. UTF-8 is expected, with Windows-1252 as fallback for older exports.
- Limits: 5 MB and 5000 rows. An `.xlsx` file is refused with an explanation of how to
  save it as CSV.
- The uploaded file is not kept.

## Data changes
- `GroundTenure` gets `Unknown`. The column stores text, so no migration is expected.
- No new tables.

## Application
- `CsvReader`: small parser, no package.
- `ResidentImportService`: `PreviewAsync` and `ImportAsync` share one method that
  builds the result, so the preview and the import cannot disagree.
- Residents are created through the existing `ResidentMapping` and `Lot` rules.

## Endpoints
| Method | Path | Policy |
|---|---|---|
| POST | `/api/import/residents/preview` (multipart: file, startDate) | CanEdit |
| POST | `/api/import/residents` (multipart: file, startDate) | CanEdit |

New error codes, translated in `nl.ts`: `import.file_required`, `import.file_too_large`,
`import.not_csv`, `import.missing_columns`, `import.too_many_rows`, `import.empty`,
`import.lot_number_invalid`, `import.value_too_long`, `import.too_many_cells`,
`import.lot_occupied`, `import.lot_has_errors`, `import.changed`,
`occupancy.tenure_required`.

## Tests
- CSV: separators, quotes, line breaks in cells, byte order mark, Windows-1252,
  empty lines.
- Columns: any order, `*` and case ignored, missing required, unknown ignored.
- Billing: `Per post`, empty, `Per e-mail`, `Digitaal (Peppol/Zoomit)`.
- Partners on one lot; missing lot created; existing empty lot used; occupied lot
  skipped; one bad row skips the whole lot; importing twice adds nothing.
- Preview saves nothing; a failed save stores nothing.
- `Unknown` ground: filter works; starting an occupancy by hand with it is refused.
- `EndpointAuthorizationTests`: both endpoints are CanEdit.

Manual check with made-up data on a scratch PostgreSQL database, with about 900 rows.
Frontend: build and lint.

## Decisions during implementation
- Cell lengths are checked against the database limits (e.g. house number 20), so one
  long cell is an error on its row instead of a failed import.
- A row with more filled cells than the header is an error, because its values have
  probably shifted. A quote that is never closed makes the file invalid.
- If a lot changes between the checks and saving, the import stops (`import.changed`).
- "Grond wijzigen" cannot set `Unknown` either, and makes the user choose on such a lot.
- Reading upload forms moved from `DocumentEndpoints` to the shared `UploadForm`.
- No migration was needed. The manual check ran on a temporary PostgreSQL server with
  about 900 made-up rows: preview equals import, partners, skipped lots, accents and line
  breaks, importing twice, Helper refused (403), document upload still works. The
  screens were not checked in a browser.

## Not in this feature
- Reading `.xlsx` directly (needs a package).
- Updating existing residents from a spreadsheet, or exporting.
- Importing past occupants, notes or documents.

## Branch
`feature/005-spreadsheet-import` from `main`.
