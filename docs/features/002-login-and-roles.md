# 002 – Login and roles

Status: implemented (2026-12-11)

## Goal
Only known people can use MobileHomes, and each sees and does what their role
allows: **Owner** and **Staff** everything, **Helper** read-only (plus notes, which
come in a later feature). After this feature the API no longer has to be limited to
Development (deployment itself is a separate feature).

## Behaviour

### Logging in
- Login with **email and password**. Checkbox "Ingelogd blijven": stay logged in for
  14 days on this device (sliding); otherwise until the browser is closed.
- Wrong email or password gives one generic message (no hint which was wrong).
- **Lockout:** after 5 wrong passwords the account is locked for 15 minutes.
- **Inactive** accounts cannot log in.
- Logout from the menu.
- Passwords: at least **12 characters**, no other composition rules (length is what
  matters; easier for staff to remember a sentence).

### First Owner
- Created once from the command line on the server:
  `dotnet run --project src/MobileHomes.Api -- create-owner <email> "<name>"`;
  the password is asked twice and not echoed.
- Works only when there is **no active Owner** (so it also serves as recovery if all
  owners were deactivated). Otherwise it refuses.

### Accounts (Owner and Staff)
- Page **Gebruikers**: list of users with name, email, role, active/inactive, last
  login.
- **Create** a user: name, email, role, temporary password. The user must choose a
  new password at first login.
- **Edit** name and role. Email is fixed (create a new account instead).
- **Reset password**: set a new temporary password; the user must change it at next
  login. Also unlocks a locked account.
- **Deactivate / reactivate.** Deactivation also logs the user out everywhere
  within a minute.
- Rules:
  - You cannot deactivate yourself or change your own role.
  - There must always be at least one active Owner (the last active Owner cannot be
    deactivated or given another role).
  - Owner and Staff have equal rights, also for accounts (per SPEC.md). Staff can
    therefore also create or change Owners.
- One role per user.

### Must change password
- A user with a temporary password can only change their password (and log out)
  until they have done so; every other API call returns 403 with code
  `auth.password_change_required`, and the UI shows the change-password page.
- Any user can change their own password from the menu (current + new password).

### Roles in the app
| Action | Owner | Staff | Helper |
|---|---|---|---|
| View lots, residents, history | ✓ | ✓ | ✓ |
| Change lots, occupancy, residents | ✓ | ✓ | – |
| Manage accounts | ✓ | ✓ | – |
| Own password | ✓ | ✓ | ✓ |

The UI hides actions a role cannot use; the API enforces it (403).

## Data changes
- `AppDbContext` becomes an `IdentityDbContext<AppUser>` (ASP.NET Core Identity,
  package already approved). Migration `AddIdentity` adds the standard Identity
  tables (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, …).
- `AppUser : IdentityUser` (Infrastructure only) adds `DisplayName`, `IsActive`,
  `MustChangePassword`, `CreatedAt`, `LastLoginAt`.
- Roles **Owner**, **Staff**, **Helper** are seeded by the migration (fixed ids).
- Domain does not change; it will only store user ids (notes, documents).

## Design
- **Application**: `UserService` holds the account rules (last Owner, not yourself,
  password length, must-change) over an `IIdentityService` interface;
  `ICurrentUser` (id, role) for the logged-in user. Tests use fakes.
- **Infrastructure**: `IdentityService` implements `IIdentityService` with
  `UserManager`/`SignInManager`; `AppUser`; Identity configuration (password,
  lockout, security stamp checked every minute so deactivation and role changes
  apply quickly).
- **Api**:
  - Cookie authentication (`HttpOnly`, `Secure`, `SameSite=Strict`); API calls get
    401/403, never a redirect.
  - **Fallback policy: every endpoint requires a logged-in user** unless marked
    anonymous (only login).
  - Policies `CanRead` (all roles), `CanEdit` (Owner, Staff); `CanWriteNotes` is
    added with the notes feature. GET endpoints use `CanRead`, all changes `CanEdit`.
  - Must-change-password is enforced by an authorization requirement on all
    policies, except the auth endpoints.
  - `create-owner` command handled in `Program.cs` before the web host starts.
  - The "Development only" startup guard from 001 is removed.
- **Web**:
  - On start, `GET /api/auth/me`; not logged in → **Inloggen** page; must change →
    **Wachtwoord wijzigen** page.
  - Any 401 later (session expired) returns to the login page.
  - Menu shows the user's name, Gebruikers (Owner/Staff), Wachtwoord wijzigen,
    Uitloggen.
  - Edit buttons are hidden for Helpers.
- **CSRF:** the cookie is `SameSite=Strict` and the API only accepts JSON bodies, so
  other sites cannot make the browser send authenticated changes.

## Endpoints
| Method | Path | Policy | Purpose |
|---|---|---|---|
| POST | `/api/auth/login` | anonymous | `{ email, password, rememberMe }` → current user |
| POST | `/api/auth/logout` | logged in | Log out |
| GET | `/api/auth/me` | logged in | Current user: id, email, name, role, mustChangePassword |
| POST | `/api/auth/change-password` | logged in | `{ currentPassword, newPassword }` |
| GET | `/api/users` | CanEdit | List users |
| POST | `/api/users` | CanEdit | Create `{ email, displayName, role, temporaryPassword }` |
| PUT | `/api/users/{id}` | CanEdit | Update `{ displayName, role }` |
| POST | `/api/users/{id}/reset-password` | CanEdit | `{ temporaryPassword }` |
| POST | `/api/users/{id}/deactivate` | CanEdit | Deactivate |
| POST | `/api/users/{id}/activate` | CanEdit | Reactivate |

Existing `/api/lots…` and `/api/residents…` endpoints: GET → `CanRead`, others →
`CanEdit`.

New error codes (translated in `nl.ts`): `auth.invalid_credentials`,
`auth.locked_out`, `auth.password_change_required`, `auth.wrong_password`,
`user.password_too_short`, `user.email_taken`, `user.email_invalid`,
`user.not_found`, `user.cannot_change_self`, `user.last_owner`,
`user.role_invalid`, `user.name_required`, `auth.forbidden` (403).

## Tests
Application (`UserService`, with a fake `IIdentityService`):
- create: name and valid email required, role must be Owner/Staff/Helper, password
  ≥ 12 characters, duplicate email → conflict, new user must change password
- update: cannot change own role; cannot change the last active Owner's role
- deactivate: not yourself; not the last active Owner; reactivate works
- reset password: sets must-change and unlocks
- change own password: wrong current password rejected; clears must-change
- create-owner: refused when an active Owner exists; allowed when none

Api (no database, no new package): build the endpoint table and check that
- every `/api` endpoint except `/api/auth/login` requires authorization
- GET lot/resident endpoints use `CanRead`, all other lot/resident and all
  `/api/users` endpoints use `CanEdit`
  (so a forgotten policy on a future endpoint fails a test).

Manual check against PostgreSQL: create-owner, login, 401 without cookie, Helper gets
403 on a change, lockout after 5 wrong passwords, deactivated user's session stops
working, must-change-password flow. Frontend: build and lint.

## Not in this feature
Two-factor authentication, password reset by email, audit log of who changed what,
notes (and `CanWriteNotes`), deployment (HTTPS, hosting, data-protection key
storage, serving the SPA from the API).

## Decisions during implementation
- Staff may manage Owner accounts too (confirmed).
- A role change logs the user out (their cookie carries the old role); they log in
  again with the new role.
- An inactive account gets the same "wrong email or password" message as a wrong
  password, so the login page does not reveal which accounts exist.
- Policies are defined in Application (`Policies`), so names are shared by API and
  tests. A `LoggedIn` policy covers the auth endpoints that must work with a
  temporary password.
- Endpoint wiring moved to `AppSetup` so the tests can build the real endpoint
  table; the test project has a `FrameworkReference` to ASP.NET Core (part of the
  SDK, not a package).
- EF Core SQL logging is set to Warning in Development to keep the console readable.
- Verified against PostgreSQL: create-owner (and its refusal), 401 without login,
  must-change flow, Helper 403 on changes and on `/api/users`, lockout after 5
  failures, a deactivated user's session rejected after 50 s, login via the Vite
  proxy.

## Branch
`feature/002-login-and-roles`, branched from `feature/001-lots-residents-occupancy`
(001 is not merged into `main` yet).
