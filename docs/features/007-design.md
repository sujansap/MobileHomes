# 007 – Design

Status: implemented (2026-12-13)

## Goal
The app works, but looks like a default template: white boxes with grey lines, underlined
links everywhere, names and actions that look the same, nothing that says "park". You want
it to look designed, both for the office and to show it on GitHub.

Your choices: **side menu**, **tiles + list** for the lots, **green park** look.

Result: same functions, same addresses, same permissions, better looking and easier to
scan. Frontend only: no API, database or npm package changes.

## What changes

**1. Style basics** (`src/index.css`)
- Colours: deep pine side menu (`#12372f`), cool light background (`#f1f5f3`), white
  surfaces, the current green (`#1f6f5c`) for main buttons and links. **Yellow (`#f2c14e`)
  only means "needs attention"**: an empty lot or an open note.
- One font, Figtree (free OFL licence), stored in the project with its licence file. No
  request to Google. System font as fallback. Equal-width digits for numbers and dates.
- Fixed scales for spacing and text size. Fewer borders. Links are underlined on hover,
  and always inside running text. Clear focus ring for keyboard users.
- Four button kinds: main (one per screen), normal, quiet, danger.
- Keep the existing class names, so pages not listed below get the new look through CSS.

**2. Side menu** (`src/App.tsx`, new `src/components/Icon.tsx`)
- Left: name, menu items with icons, current page highlighted. Bottom: your name and role,
  change password, log out. Users stays hidden for Helpers (`useCanEdit`).
- Phone: a top bar with a menu button that opens the same menu; closes after a choice
  and with Escape.
- Icons are a few small inline SVGs, not a package. Also a matching `public/favicon.svg`.

**3. Lots** (`src/pages/LotsPage.tsx`, new `src/components/LotTiles.tsx`)
- Tiles are like number plates: large lot number, residents' full names, ground type. Empty lots get a
  dashed yellow outline and the word "Leeg", so colour is never the only signal.
- The whole tile is one link. *Tegels / Lijst* switch; the browser remembers the choice.
- Line under the title: "40 standplaatsen · 4 leeg", from two calls to the existing
  `api.lots.list` (`totalCount`).
- Filters and pages of 50 stay as they are, in both views.

**4. Lot page** (`src/pages/LotPage.tsx`)
- Wide screen, two columns. Left: current residents, documents, notes. Right: earlier
  occupants as a timeline. Phone: one column, current residents first.
- Large number plate in the header. "Verwijderen van standplaats" becomes a quiet action,
  so it no longer looks like the resident's name. "Nieuwe bewoner(s)" is the main button
  on an empty lot.

**5. Other pages**
- Logbook (`NotesPage.tsx`, `NoteList.tsx`): search, category and status stay visible;
  dates, lot number and checkboxes move under "Meer filters", which opens by itself when
  one is in use. The status is easier to spot in each note.
- Resident (`ResidentPage.tsx`): contact details beside lots; documents and notes below.
- Login and the demo waiting screen: branded, centred card on a pine background.
- Residents, users, import, document types, note page: new look through CSS, with small
  markup fixes only where needed.
- One shared loading and empty state in `components/common.tsx`.

New Dutch texts go in `src/texts/nl.ts`. Reuse `useLoad`, `useCanEdit`, `Pager`,
`ErrorMessage` and `StatusBadge`.

## Order of work
1. Branch `feature/007-design` from `main`; write `docs/features/007-design.md` from this
   plan.
2. Style basics, side menu and lots screen. **Stop and show you screenshots** (desktop and
   phone), so you can steer before the rest is done.
3. Lot page, logbook, resident, login, then the remaining pages.
4. Add a short "UI design" section to `docs/ARCHITECTURE.md`. Commit when you say so.

## Checks
- `npm run lint`, `npm run build`, `dotnet test` (nothing should change there).
- Run locally with the made-up demo data on a temporary PostgreSQL server, as for feature
  006, and take screenshots of every page at 1280 px and 390 px wide.
- In the browser: both roles log in; the Helper still sees no edit buttons or confidential
  documents; tiles/list switch, filters and paging; phone menu; waiting screen.
- Text contrast of at least 4.5:1, keyboard-only use, long names, empty lists, and no
  sideways scrolling on a phone.

## Not in this feature
Dark mode, a dashboard, a real map of the park (there is no location data), demo login
buttons, and README screenshots. The last two fit well right after this one.

Merging to `main` also updates the online demo and resets its data.

## Branch
`feature/007-design` from `main`.

## Decisions during implementation
- Tiles show full names: the API sends each name as one text, and splitting off a surname
  goes wrong for names such as "de Boer".
- The choice between tiles and list is kept in the browser (`localStorage`).
- "Afgehandeld", "Vervallen" and "Inactief" are grey, so yellow keeps its one meaning.
- "Meer filters" shows how many of its filters are in use, so a closed panel hides nothing.
- Login, the first password and the demo's waiting screen share `components/Welcome.tsx`.
- Checked in headless Chrome with the demo data, every page at 1280 and 390 px: no sideways
  scrolling, text contrast at least 4.5:1, a very long name, both roles, filters, forms,
  the phone menu and the waiting screen. Not checked: other browsers and a real phone.
