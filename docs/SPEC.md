# Spec

## Problem
A mobile home park with about 900 lots runs its administration from one spreadsheet
and a paper archive:

- The spreadsheet holds residents: name, address (with country), email, billing
  preference (online or by post), language, whether they own or rent the ground, and
  their lot number.
- Contracts, ID copies and letters are kept in physical folders, one per lot number.
- Visits and questions at the office (complaints, requests, messages for colleagues)
  are written on paper and cannot be searched or followed up.

Information is scattered, hard to search, unavailable outside the office, and has no
history when a lot changes hands. The app replaces the spreadsheet, the scanned
archive and the paper notes with one web app that the owner can also check from
anywhere.

## Domain facts
- The park has **lots**, identified by a number. The lot number **is** the
  "mobile home number" used in the office and on the paper folders.
  A lot can be **empty**.
- A resident always **owns the mobile home** standing on the lot.
- The **ground** is either **owned** by the resident or **rented** from the park.
- A lot can be registered to **more than one resident** (for example two partners).
- A lot can get a **new owner**; the history of who occupied a lot must be kept.
- Every occupant pays a **yearly maintenance fee** (includes fire insurance).
  Occupants who rent the ground also pay **ground rent**. Electricity and water are
  billed on usage. Gas is bought by residents from a third party.
- Invoices are produced by a **third party** in its own closed software.
- Residents sometimes sublet their home for short periods (about 2 weeks); this is
  not tracked.

## Users and roles
| Role   | Who                       | Access                                              |
|--------|---------------------------|-----------------------------------------------------|
| Owner  | Park owner ("big boss")   | Everything                                          |
| Staff  | Office staff              | Everything (same as Owner)                          |
| Helper | Office/park helper        | Create notes; read-only on everything else          |

Later: **Tenant** (resident) role, through a portal to view their own documents,
electricity usage and so on.

## First version (in scope)
1. **Login** with the three roles above. Owner/Staff manage user accounts.
2. **Lots**: list of all lots with number, status (occupied/empty), ground tenure
   (owned/rented), current residents. Search by lot number or resident name.
3. **Residents**: name, email, one or more phone numbers, postal address incl.
   country, preferred language, billing preference (online/post), and a free-text
   **remarks** field for anything that does not fit the other fields.
   One or more residents per lot (for example partners who own it together).
4. **Occupancy history**: when a lot changes hands, the previous occupancy is closed
   (end date) and a new one started; past occupants stay visible.
5. **Documents**: upload PDFs and photos (contracts, ID copies, letters) to a lot,
   optionally linked to a resident; with a document type, date and description.
   View and download. Paper copies are found by lot number. Document types are
   created as you go; a type can be marked confidential (e.g. ID copies), and then
   the Helper cannot see those documents. Owner/Staff can correct or delete documents.
6. **Notes** (logbook): date/time, author, optional lot, optional resident, category,
   free text, optional status (Open, In progress, Resolved; none = informational).
   Users create categories as they go. A note without a lot is about the park in
   general. Filter by lot, category, status, date and text. Follow-ups (text and/or
   status change) by every role. Notes can be edited or voided, never deleted.
7. **Import**: one-off import of the existing spreadsheet (saved as CSV), with a
   preview. Its `ID` column is the lot number; rows with the same `ID` are partners.
   It has no start date or ground tenure: one start date is chosen for the whole
   import, and the ground becomes "unknown" until the office fills it in.
8. **UI in Dutch**, works in a desktop browser and is usable on a phone.
9. **Reachable from anywhere** (hosted, HTTPS).

## Not now
- Meter readings (electricity, water) and export for the third-party invoicing
  (planned next).
- Fees, invoices, payments, paid/unpaid tracking.
- Assigning notes to people / task lists (the model should allow adding it later).
- Photos on notes.
- Tenant portal and the Tenant role.
- More UI languages (English, French, German come with the tenant portal).
- Tracking short-term sublets of homes.
- Multiple parks in one installation (each park gets its own installation, see
  docs/ARCHITECTURE.md).

## Open questions
- Privacy (GDPR): how long are documents of former residents kept after they leave?
  (Who sees ID copies is settled: confidential types are Owner/Staff only.)
- Where the park's own contact details, name and logo should come from (settings).
