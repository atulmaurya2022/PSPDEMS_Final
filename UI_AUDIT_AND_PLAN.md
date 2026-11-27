# EMS UI/UX Audit and Implementation Plan

Date: 27 November 2026. Branch: DEV_3. Status: **approved with the recommendations. Phases 0 to 4 (security, foundation, navigation, sign-in and system pages, masters) are done; Phases 5 to 9 have not started.**

## 1. How the audit was done

- Scanned all 120 view files, the shared layout, stylesheets and scripts.
- Rendered 45 pages at 1366px and 390px, and the list screens again at 1024px and 768px, in an isolated copy with no database and a made-up user. Six "Add" popups were rendered at 1366px.
- Because the data was fake, tables are empty, and nothing here was tested against real data or the running application.

**Not rendered in this pass:** Audit Log (needs server data), Disease Trend by department, View and Edit popups, approve and reject popups, expired-medicine details and print views, health profile form, session-timeout warning. Doctor Diagnosis, Others Diagnosis, Immunization and Medical Examination screens were rendered during their earlier redesign.

## 2. Fix before release: not UI issues

These were found while reading the code. They are outside a UI change and need separate approval.

| # | Severity | Finding | Where |
|---|---|---|---|
| S1 | **Critical** | **Password sign-in does not check the password.** `GetByEmailAndPasswordAsync` matches only the user name (AD ID, email or full name) and never uses the password. `POST /Account/Login` then signs that user in. Anyone who can reach the site and knows or guesses a name could sign in as that user, administrators included. The login page does not show this form, but the endpoint is still there. | `Services/AccountLoginRepository.cs:18`, `Controllers/AccountController.cs:40-67` |
| S2 | High | Store Compounder Summary Report has no `[Authorize]` attribute (the policy line is commented out) and there is no application-wide fallback policy. | `Controllers/StoreCompounderSummaryReportController.cs:10` |
| S3 | High | The session-override page writes the password into a hidden field. | `Views/Account/ConfirmSessionOverride.cshtml` |
| S4 | Medium | Connection String Encryption Utility is available to any signed-in user, and accepts a connection string in the URL. | `Controllers/TestEncryptionController.cs` |

S1 to S4 come from reading the code. None was attempted against a running system.

**Recommendation for S1:** if only Windows sign-in is used, remove the password actions (`Login` POST, `ProceedConfirmedLogin`, `ConfirmSessionOverride`).

### Phase 0 result

| # | Done |
|---|---|
| S1 | Removed the password actions (`Login` POST, `ProceedConfirmedLogin`, both `ConfirmSessionOverride`) and `GetByEmailAndPasswordAsync`. Windows sign-in is unchanged. |
| S2 | Added `[Authorize]` to the Store Compounder Summary Report. The screen-level policy stays commented out, so any signed-in user can still open it. |
| S3 | Deleted `Views/Account/ConfirmSessionOverride.cshtml`. |
| S4 | Utility limited to roles whose name contains "admin" (new `AdminOnly` policy). Removed the URL parameter and the `EncryptConnectionString` endpoint. |

Checks: 20 request-level checks passed against the real controllers with fake data services. The `AdminOnly` policy in that test was a copy of the one in `Program.cs`. Unit tests: 16 pass and 1 fails (`GenerateEncryptedDefaultConnectionString`), the same counts as before the change.

**S5 (open, needs action): a database password is in Git history.** The last committed version of `TestEncryptionController.cs` contains it in plain text. No current file contains it. **Change that database password**; deleting it from the code does not remove it from history.

## 3. Main UI findings

### Critical: blocks use

| # | Finding |
|---|---|
| U1 | **No navigation on phones.** The top menu is hidden below 768px and the button that opens the side menu is commented out. |
| U2 | The hidden side menu is also wrong: it lists screens that do not exist (User Master under `UserMaster`, Doctor Master, Login Reports, Medicine Issue Reports) and ignores the user's permissions. |
| U3 | **18 list screens overflow sideways on phones** (123 to 207px): all 16 master screens, Compounder Indent and Store Indent. Headings are squeezed into a narrow column. |
| U4 | **The table "Search:" box is invisible** on the list screens. The label shows but the input has no border or background. |

### High

| # | Finding |
|---|---|
| U5 | Master screens have two search boxes (one in the header, one above the table). |
| U6 | Add popups open with every required field already outlined red, before the user types (seen on User, Medicine Base and Employee). |
| U7 | At least five different page designs: master screens, reports, dashboards, Admin Dashboard, plain pages (Near Expiry, Store Issue). |
| U8 | Page titles range from 20px to 40px. Input heights range from 31px to 49px; page-size dropdowns are 31px beside 41-43px fields. |
| U9 | Raw field names shown to users on Reference Hospital: "description", "contact_person_name", "contact_person_email_id". |
| U10 | Font Awesome icons are used 53 times but the library is not loaded, so they are blank (error pages, logout, expired medicine, audit log). |
| U11 | Session-override and logout pages are unstyled, and show the full application menu to a user who is signing in or out. |
| U12 | At 768px the top menu wraps onto two rows below the header. |

### Medium

| # | Finding |
|---|---|
| U13 | Feedback is inconsistent: 144 uses of browser `alert()` and 34 of `confirm()` alongside custom alerts. |
| U14 | 3,493 lines of CSS sit inside 30 views. `site.css` has 1,122 `!important` rules, and 140 different colours are in use. |
| U15 | Accessibility: many labels are not linked to their inputs (476 `<label>` tags without `for`, including read-only captions); some fields and icon buttons have no accessible name. |
| U16 | Five views load Select2 from a public CDN although a local copy exists. They will fail on a network without internet access. |
| U17 | 188 `console.log` / `console.debug` calls in views. |
| U18 | The Inter font is named in the styles but never loaded. |
| U19 | Unused files: `site - Copy.css`, `site_login.css`, `login.custom.css`. |
| U20 | Button wording is uneven ("Add User Master", "Add Role Master", "Add Disease"), in all capitals on master screens only. |
| U21 | The indent popups show a "18/50 characters" counter under the Indent Type dropdown before anything is chosen. |

### Existing script errors found earlier

| # | Finding |
|---|---|
| J1 | Medical Examination: inline scripts run before jQuery loads. On first load of Approval, the selected count and grid shortcuts do not work. |
| J2 | Immunization: `window.checkForExistingRecord = checkForExistingRecord;` throws a ReferenceError. |

## 4. Approach

1. **One shared stylesheet** (`wwwroot/css/app.css`), grown from the design already approved on the diagnosis screens: 36px controls, 20px page titles, one header card, one table style, one popup style, one badge palette.
2. Load it from the layout, then move modules onto it **one group at a time**, removing each view's own `<style>` block as it moves.
3. Change markup and CSS only. Keep every ID, `name`, `asp-for`, class used by scripts, column and button.
4. No new libraries. Reuse Bootstrap 5, Bootstrap Icons, DataTables, Select2 and jQuery UI.

## 5. Plan by phase

| Phase | Pages | Problems | Improvements | Files | Risk |
|---|---|---|---|---|---|
| **0. Security** (separate approval) | Sign-in, one report, utility page | S1-S4 | Remove or fix the password actions; add authorization | 2-3 controllers, 1 repository, 1 view | **Changes authentication behaviour.** Confirm nobody uses password sign-in first. |
| **1. Foundation** | All | U4, U8, U14, U18 | Shared stylesheet and tokens; visible table search; consistent focus, disabled, read-only and validation states | new `app.css`, `_Layout.cshtml`, `site.css`, `master-common.css` | Highest visual reach: a shared rule can affect any screen. Check all pages before and after. |
| **2. Navigation** | Header, menu | U1, U2, U12 | Menu button on small screens; side menu built from the same permission-filtered menu as the top bar; no wrapping at tablet width | `_Layout.cshtml`, CSS | Menu scripts in `site.js` must keep working. Permissions are unchanged. |
| **3. Sign-in and system pages** | Login, session override (2), logout, error (2) | U10, U11 | Redesigned sign-in with branding, Windows sign-in button, clear errors, loading state; matching styled pages without the app menu | `Account/*`, `Error/*`, `Shared/Error.cshtml` | Keep the same forms, actions and anti-forgery tokens. |
| **4. Masters** (16 modules) | Plant, Department, Employee, Dependent, Ambulance, Medicine Base, Category, Diagnosis, Disease, Exam Category, Medicine, Reference Hospital, User, Role, Screen, Role Mapping | U3, U5, U6, U9, U20 | Responsive header and toolbar; one search; scrolling tables; consistent Add, Edit, View popups; readable labels | each `Index`, `_CreateEdit`, `_View`; `PlantMaster/_AuditDetails` | Large inline scripts depend on IDs and classes. Merging the two search boxes and changing when validation shows **needs script edits** (decision 2). |
| **5. Transactions** | Compounder Indent, Store Indent, Expired Medicine, Health Profile | U3, U10, U21 | Responsive item grids and popups, consistent actions and status badges | `CompounderIndent/*`, `StoreIndent/*`, `ExpiredMedicine/*`, `EmployeeHealthProfile/*` | **Highest risk.** Indent screens hold thousands of lines of script that build rows and read cells by position. Column order stays; test every workflow with real data. |
| **6. Dashboards** | Doctor, Compounder/Pharmacist, Store, Admin | U7 | One card style and grid; consistent headings; compact tiles on phones | `Dashboard/*`, `AdminDashboard/Index` | Tiles open popups through `data-` attributes; keep them. |
| **7. Reports** (16 screens) | All report screens | U7, U8 | One header and filter panel; 20px titles; consistent summary cards and tables; check print layout | report views, `report*.css` | Print and export must be compared before and after. |
| **8. Remaining** | Audit Log, Email Config, Encryption utility, earlier redesigned screens | U10, U15, U16 | Align to the shared stylesheet; local Select2; labels and accessible names | related views | Email editor (CKEditor) needs a separate check. |
| **9. Verification** | All | | Build; render every page before and after at 1366, 768 and 390px; console check; compare scripts, IDs and field names; manual workflow checklist | none | Real save, approve, export and print need your environment or a test database. |

Each phase would be delivered and reviewed before the next starts.

### Phase 1 result

New `wwwroot/css/app.css`, linked from `_Layout.cshtml`. `site.css`, `master-common.css` and the views were not edited.

- Text inputs and dropdowns are 36px (before: 31 to 49px). Small inputs inside data grids are unchanged.
- Buttons are 36px unless their text wraps (U3, fixed in Phase 4).
- `.master-title` and `.dashboard-title` headings are 20px (reports were 40px). Pages with a plain `h2` heading wait for Phases 3, 6 and 7.
- U4 fixed: the table search box has a border and sits beside its label.
- U18 fixed: one installed font stack replaces the never-loaded Inter.
- Consistent focus ring, error and valid borders; read-only and disabled fields are now shaded.

Checks: All rendered pages and six Add popups compared before and after at 1366, 768 and 390px with fake data. The already redesigned screens were pixel-identical. No new script errors and no added sideways scrolling. Audit Log could not be rendered.

### Phase 2 result

- U1 fixed: below 1200px a menu button opens a side menu.
- U2 fixed: the side menu is built from the same list as the top menu, so screens, names, permissions and plant-specific hiding match. The placeholder links are gone.
- U12 fixed: the top menu now shows only from 1200px. Before, it wrapped and overlapped the title between 768 and 1024px.
- Removed the 120px gap above page content below 768px.
- Changed: `Views/Shared/_Layout.cshtml`, `wwwroot/css/app.css`. `site.js` was not edited.

Checks: no header overlap at widths from 320 to 1920px with long user names; open, expand, close, Escape, keyboard and 44px touch targets checked at 390 and 1024px; top-menu dropdowns and account menu still open at 1366px; desktop captures show no visible change.

### Phase 3 result

- Sign-in redesigned: brand panel and form side by side, stacked on phones. Windows sign-in only; same form, action, anti-forgery token, error message and details line.
- Session override, logout and both error pages share the same standalone frame (`Views/Shared/_SystemLayout.cshtml`, `wwwroot/css/system.css`) with no application menu. U10 (blank icons) and U11 fixed for these pages.
- **Bug fixed: unhandled errors showed a blank browser error.** `ErrorController` sends `Controllers.ErrorViewModel`; the view expected `Models.ErrorViewModel`, so the error page itself threw.
- **Bug fixed: "Go to Homepage" led to a second 404** (`/Home/Index` does not exist). It now goes to the Dashboard, or to sign-in when not signed in.
- The unused development-mode boilerplate was removed from `Shared/Error.cshtml`.
- The logout page no longer runs the session-timeout script, since the session has ended. It still clears browser storage.

Checks: 49 checks against the real account and error controllers with a fake user store and simulated sign-in, at 1366, 390 and 320px. Not tested with real Windows authentication.

### Phase 4 result (16 master modules)

- U3: no sideways scrolling at 1366, 768 or 390px; header search and Add stack on phones. DataTables responsive mode is unchanged.
- U5: one search box (the header one). It now reacts to paste and clear as well as typing.
- U6: Add popups open without errors and Save is clickable. Pressing Save on an incomplete form marks every invalid field and sends nothing. Edit popups validate on opening as before.
- U9: readable labels on Reference Hospital (7 fields) and Role Mapping (2 fields).
- U20: "Add User Master" style wording shortened to "Add User" (also Plant, Department, Ambulance, Category, Diagnosis, Role, Screen), no forced capitals.
- **Existing bug fixed (13 modules):** after the "already exists?" check, Save stayed disabled until another field was edited. A user who filled only the name could not save.
- Changed: each module's `Index.cshtml`, two `_CreateEdit.cshtml` files, `app.css`.
- Not changed: `MedRefHospital` has no field validation in its submit handler (it relies on the form's built-in rules), as before.

Checks with fake data: 800 layout and popup checks; all 16 Add forms send the save request with valid values; the 14 modules with a duplicate check send nothing when the server answers "exists". No real database save, edit or delete.

## 6. Decisions needed

1. **Security (Phase 0):** fix now, separately, or leave to another owner?
2. **Small script changes:** allow them where a UI fix needs one (U5, U6, U13, J1, J2)? Without this, those stay as they are.
3. **Username and password on the login page:** your request asks for username, password and show/hide. The application signs in with Windows, and the only password path is the one in S1. **Recommendation: keep Windows sign-in only** and do not add password fields.
4. **Browser `alert()` / `confirm()` (U13):** replacing them changes script behaviour in many places. **Recommendation: leave for a later task.**
5. **Baseline:** the working tree holds many uncommitted changes (over 100 entries in `git status`), including the removal of the right-click block and second-tab logout from the layout. **Recommendation: commit before Phase 1** so each phase can be reviewed and reverted on its own.

**Suggested order:** Phase 0, then 1 to 3, which fix the worst problems and set the design, then 4 to 9.

## 7. What cannot be promised

- Only Chrome has been used. Other browsers need checking.
- Create, edit, delete, approve, export and print cannot be confirmed without a database and signed-in users.
