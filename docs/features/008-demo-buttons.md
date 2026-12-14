# 008 – Demo buttons and README

Status: implemented (2026-12-14), on the live demo since 2026-12-14

## Goal
Anyone who finds the project on GitHub can try the online demo with one click, without a
password, and without being able to leave files behind for the next visitor.

## What a visitor sees
1. The login page of the demo has two buttons instead of the email and password fields:
   - **Bekijk als eigenaar**: sees and can change everything.
   - **Bekijk als hulp**: reads everything except confidential documents; adds notes.
2. Below the buttons, and on the waiting screen, one or two lines in English: what this is,
   that the data is made up, and that the app itself is in Dutch.
3. Uploading is switched off. The places stay visible, so people can see the app can do it:
   - *Document uploaden* shows "Uploaden is uitgeschakeld in de demo." instead of the form.
   - *Bewoners importeren* shows its explanation with the same message instead of the form.
4. The example documents can still be opened, edited and deleted.

The normal app does not change: it keeps its login form and uploads.

## API
| Method | Path | Policy | |
|---|---|---|---|
| POST | `/api/auth/demo-login` | anonymous | `{ "role": "Owner" }` or `"Helper"`; sets the login cookie, returns the current user |

- The endpoint **only exists when `Demo:Enabled` is true**. In the real app it is not
  registered at all, so a mistake in a check cannot open a door there.
- It can only log in the two demo accounts; any other role gives `auth.invalid_credentials`.
- It counts for the same limit as the normal login: 30 per minute for all visitors together.
- Uploading a document and both import endpoints get `DisabledInDemo` (403 `demo.disabled`).
  The server refuses them, not only the screen.

## The demo password disappears
The demo accounts get a random password at every start that nobody knows or sees. So:
- `Demo:Password` is removed from the code, `render.yaml` and `docs/DEMO.md`;
- there is no password to send, leak or change. The old one stops working;
- you can delete `Demo__Password` in Render afterwards. Leaving it there does no harm.

## README
In English, at the top:
- what the app is and for whom, in two sentences;
- the demo link, with "the first visit can take about a minute" and "the app is in Dutch";
- screenshots with English captions: lots as tiles, a lot page, the logbook, and the phone
  view. Made-up demo data only, stored in `docs/images/`;
- a short list of what is interesting in the code: layers, roles and permissions,
  occupancy history, tests.

The existing setup and structure parts stay, below that.

## Data changes
None. No migration and no new packages.

## Tests
- `demo-login` does not exist outside demo mode, and is the only extra anonymous endpoint
  inside it (`EndpointAuthorizationTests`).
- Uploading and importing carry `DisabledInDemo`; reading documents does not.
- Demo mode starts without a password setting.
- In the browser, with a temporary PostgreSQL server: both buttons, the Helper's limits, the
  switched-off uploads (screen and direct request), the login limit, and the normal build
  still showing the normal login form and upload form.
- After merging: both buttons on the live demo.

## Decisions during implementation
- The 2 MB upload limit of the demo is gone, because nothing can be uploaded there.
- Checked in headless Chrome with a temporary PostgreSQL server: both buttons, the Helper's
  limits, uploads refused on screen and by direct request, the login limit, and the normal
  app with its login, upload and import forms.
- Checked on the live demo (2026-12-14): both buttons, the Helper's limits, example
  documents open, uploads refused. Not checked: waking up after 15 idle minutes.

## Known limits
- Visitors share the data and can type anything in notes and names. It disappears at the
  next reset: after 15 minutes without visitors, or when you restart the API in Render.
- More visitors use up the free monthly hours sooner. Then the demo is down until the next
  month; the screenshots in the README still show the app.

## Branch
`feature/008-demo-buttons` from `main`.
