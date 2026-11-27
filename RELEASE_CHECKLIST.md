# EMS release checklist: UI redesign

The redesign was checked with made-up data, no database and Chrome only. Nothing here has been confirmed against real records. Please run these on a test copy before release.

**Use test records.** Several steps create, approve, delete or send things.

## Before deploying

- [ ] Close the open security items. Ask the project owner for the audit report.
- [ ] Back up the database and keep a copy of the current deployment to roll back to.
- [ ] Keep a sample printout and export file from the current version for comparison.

## 1. Sign-in and access (highest priority)

- [ ] Windows sign-in works.
- [ ] Sign in while already signed in elsewhere: "Yes, Continue" and "Cancel" both behave.
- [ ] Logout, and a session timeout, show the new pages.
- [ ] No script or person still signs in with a user name and password (that route was removed).
- [ ] Store Compounder Summary Report asks signed-out users to sign in.
- [ ] Encryption utility opens for an administrator and is refused to other roles. It only allows roles whose name contains "admin".

## 2. Menus

- [ ] For each role, including a Tribeni plant user: the top menu and the small-screen menu list the same screens.
- [ ] The menu opens and works on a real phone and tablet.

## 3. Master screens (sample several, especially Employee, User, Reference Hospital)

- [ ] Add, edit and delete a record.
- [ ] Save an empty form: errors show and nothing is saved.
- [ ] Fill only the required name and save: it saves.
- [ ] Enter a name that already exists: Save is refused.
- [ ] Search filters the table, and a full table is usable on a phone.

## 4. Indents

- [ ] Compounder: create, save as draft, submit, edit, view.
- [ ] Store: approve and reject; edit batches.
- [ ] A Store Indent that is **not** Store Inventory: edit and delete a medicine row (a column fix was made here).
- [ ] The medicine search in the approve popup works.
- [ ] Stock figures after approval and issue match expectations.

## 5. Expired medicine

- [ ] Issue one item and several at once to biomedical waste.
- [ ] Print the report.

## 6. Clinical screens

- [ ] Doctor Diagnosis: create, edit, approve, reject.
- [ ] Others Diagnosis: add, edit, view, approve.
- [ ] Immunization: add, edit, view, delete.
- [ ] Medical Examination Result: create; on **Edit**, Category and Test Location show the saved values.
- [ ] Medical Examination Approval: tick several, approve, reject, un-approve.
- [ ] Health Profile: load an employee, save, reload and confirm the values.

## 7. Dashboards

- [ ] Figures match what you expect for each role.
- [ ] Doctor: every tile opens its list, and a row opens the record.
- [ ] Changing the date range and near-expiry window updates the figures.

## 8. Reports

- [ ] Generate each report you rely on.
- [ ] Print Store Indent, Store Inventory and Diagnosis Census to your real printer. All columns and the title appear.
- [ ] A long date range: the table continues onto more pages with headings repeated.
- [ ] Diagnosis Census with many diseases is still readable.
- [ ] Export files match those from the current version.

## 9. Administration

- [ ] Audit Log: filter, view details, view history, export.
- [ ] Email Configuration: edit and save. Send a test message to your own address only.

## 10. After deploying

- [ ] In a browser that used the old version, pages look correct without clearing the cache.
- [ ] Check Microsoft Edge and any other browser your users have.
- [ ] Watch the application log for new errors for the first few days.
