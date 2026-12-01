# RouteWatch - Test and Verification Record

**Students (pair):** Rafael Sofian O. Guipetacio and Deniel Bern M. Miasco, BSIT 3C
**Course:** Desktop App Development - Laboratory Activities
**Repository:** https://github.com/rafael07-cell/RouteWatch

## 1. Environment

| Item | Value |
|---|---|
| OS | Windows x64 |
| SDK / target | .NET 10 (`net10.0`) |
| Shell | Developer PowerShell |
| External service | HubLink local server (PT6 package), `http://127.0.0.1:5080` |
| Local database | `%LOCALAPPDATA%\RouteWatch-Student\shipments.db` |

## 2. Automated tests

**Command:** `dotnet test RouteWatch.sln`
**Final result (after commit `f3ad819`):** 33 total, 33 passed, 0 failed.

| Case | What it verifies | Tests | Result |
|---|---|---|---|
| TC-01 | A valid response for the selected branch is stored with every field; another branch's data is rejected and stored data is unchanged | 3 | Pass |
| TC-02 | An unsuccessful HTTP status (400 BadRequest, 500 InternalServerError) is reported as a failure and saved records are kept | 2 | Pass |
| TC-03 | Invalid JSON with a success status is reported as a failure and saved records are kept | 1 | Pass |
| TC-04 | Repeated refresh creates no duplicates; updates replace existing rows, insert new ones and keep omitted ones; an empty response deletes nothing; the database rejects a duplicate branch + tracking number | 5 | Pass |
| TC-05 | Queries, filters and summaries use only the selected branch; refreshing one branch does not touch the same tracking number in another branch | 3 | Pass |
| TC-06 | Each status filter (All, Pending, InTransit, Delivered, Exception) shows only matching rows while the summary counts stay complete | 7 | Pass |
| TC-07 | CSV has the required header and one row per shipment in order; commas, quotes and line breaks are escaped and parse back exactly; export writes exactly the displayed rows; nothing displayed means no file | 5 | Pass |
| TC-08 | Saved records are available in a new session on the same database file, can be updated without duplication, and are not erased by re-initialising | 3 | Pass |
| Extra | Friendly error messages for timeout and unreachable service; a failed refresh keeps saved records and is not reported as success | 3 | Pass |
| Harness | Example test confirming the fake HTTP handler returns its configured reply | 1 | Pass |
| **Total** | | **33** | **33 passed** |

### 2.1 Defects found and fixed (test first, then fix)

Each group of tests was committed while failing (red), then the code was fixed until they passed (green).

| Step | Test result | Evidence |
|---|---|---|
| Starting project | 9 total, 1 passed, 8 skipped | `01_baseline_9-total_1-passed_8-skipped.png` |
| TC-01 to TC-03 added, before any fix | 4 passed, 3 failed | `02_TC01-03_RED-before-fix_4-passed_3-failed.png` |
| TC-02 fixed: unsuccessful HTTP status codes are now rejected | 6 passed, 1 failed | `03_TC02_after-HTTP-status-fix_6-passed_1-failed.png` |
| TC-03 fixed: invalid JSON is now reported as a failure | 7 passed, 0 failed | `04_TC01-03_GREEN-after-JSON-fix_7-passed_0-failed_and-push.png` |
| TC-04 and TC-05 added, before any fix | 7 passed, 8 failed | `05_TC04-05_RED-before-fix_7-passed_8-failed.png` |
| TC-04 fixed: refresh updates existing rows instead of adding duplicates (upsert) | 12 passed, 3 failed | `06_TC04_after-upsert-fix_12-passed_3-failed.png` |
| TC-04 fixed: unique index on branch + tracking number added to the database | 13 passed, 2 failed | `07_TC04_after-unique-index_13-passed_2-failed.png` |
| TC-05 fixed: queries filter by the selected branch | 15 passed, 0 failed | `08_TC04-05_GREEN-after-branch-filter_15-passed_0-failed.png` |
| TC-01 to TC-05 final, pushed (`624b4c0`) | 15 passed, 0 failed | `09_TC01-05_GREEN-final_15-passed_0-failed_and-push-624b4c0.png` |
| TC-06 fixed: InTransit summary count (commit `f6220b0`, see section 6); TC-07 still failing | 27 passed, 3 failed | `11_TC07_still-red-after-summary-fix_27-passed_3-failed.png` |
| TC-07 fixed: CSV escaping of commas and quotes (commit `92310c1`); TC-01 to TC-08 all pass | 30 passed, 0 failed | `12_TC01-08_GREEN-after-escape-fix_30-passed_0-failed.png` |
| Error-message tests (see 2.2) | 33 passed, 0 failed | `14_ErrorMessages_GREEN-after-fix_33-passed_0-failed.png` |

### 2.2 Error-message defect (test first, then fix)

- **Before (commit `6b5bd3c`):** the error-message tests were added and committed while failing. Result: 33 total, 31 passed, 2 failed.
  - Unreachable service: the app showed the raw .NET text (`Refresh failed: connection refused ...`) instead of a friendly message.
  - Timeout: the app showed `Refresh failed: The request was canceled ...` instead of saying the service did not respond in time.
  - The third test (saved records stay visible, failure not reported as success) already passed, so the defects were in the wording only, not in the data handling.
- **Fix (commit `f3ad819`):** refresh, load and export errors now go through one message helper (3 call sites). Result: 33 total, 33 passed, 0 failed.

## 3. Manual checks

### MA-01 - Responsive external operations

**Method:** ran the app with `dotnet run --project RouteWatch.Desktop` against the local HubLink service, after deleting the old local database so it was recreated fresh.

| Check | Expected | Observed | Result |
|---|---|---|---|
| Delay test in progress | Loading message shown, overlapping actions blocked, window stays responsive | Status read "Refreshing BR-001 using the 10-second delay test..." with "Working..." in the footer; Load saved, Refresh, Export CSV and the delay checkbox were disabled; the status dropdown could be opened during the wait | Pass |
| Delay test completes | Real result reported, controls re-enabled | "Delay test succeeded for BR-001: 5 received. Showing saved records."; cards 5 / 1 / 2 / 1 / 1; buttons enabled again | Pass |
| Normal refresh | Normal endpoint used after clearing the delay option | Delay option unticked; "Refresh succeeded for BR-001: 5 received." | Pass |
| Service unavailable, saved data on screen | Friendly failure message; saved records kept and not presented as new | Service window closed; "Refresh failed: Could not reach the service. Check the address and that the service is running. Showing previously saved records if available."; the 5 shipments stayed listed and the cards stayed at 5 / 1 / 2 / 1 / 1 | Pass |

### MA-02 - Self-contained release

**Method:**
`dotnet publish .\RouteWatch.Desktop\RouteWatch.Desktop.csproj -c Release -r win-x64 --self-contained true -o .\publish\win-x64`

| Check | Observed | Result |
|---|---|---|
| Publish succeeds | Output written to `publish\win-x64\` | Pass |
| Required files present | `RouteWatch.Desktop.exe`, `appsettings.json`, `coreclr.dll`, `e_sqlite3.dll`, `libSkiaSharp.dll`, `libHarfBuzzSharp.dll`, `SQLitePCLRaw.provider.e_sqlite3.dll` | Pass |
| Runtime bundled | `RouteWatch.Desktop.runtimeconfig.json` contains `includedFrameworks` | Pass |
| Runs outside Visual Studio | `Get-Process` path: `...\RouteWatch\publish\win-x64\RouteWatch.Desktop.exe` | Pass |
| Refresh from published exe | "Refresh succeeded for BR-001: 5 received."; cards 5 / 1 / 2 / 1 / 1 | Pass |
| CSV export from published exe | Header `TrackingNumber,Origin,Destination,Status,LastUpdatedUtc`; HUB-1004 written as `"Butuan, Agusan del Norte"` and `"Depot ""North"""`; UTC times end in `Z`; UTF-8 | Pass |
| Settings read from file | `DefaultBranch` changed to `BR-002` in `appsettings.json`; app opened with BR-002 and showed 0 saved records for that branch; value restored to `BR-001` afterwards | Pass |
| Runs on a PC without .NET | Not performed (see section 5) | Not performed |

## 4. Evidence

Screenshots are stored in `docs/evidence/`.

**Automated tests:** files `01_...` to `12_...` are described in section 2.1.

| File | Shows |
|---|---|
| `13_ErrorMessages_RED-before-fix_31-passed_2-failed.png` | Error-message tests failing before the fix |
| `14_ErrorMessages_GREEN-after-fix_33-passed_0-failed.png` | All 33 tests passing after the fix |

**MA-01 (responsive external operations):**

| File | Shows |
|---|---|
| `15_MA01_delay-test-in-progress_buttons-disabled_dropdown-open.png` | Loading state, buttons disabled, dropdown usable |
| `16_MA01_delay-test-succeeded_5-received_cards-5-1-2-1-1.png` | Delay test completed with 5 records |
| `16b_MA01_normal-refresh-succeeded_delay-box-cleared.png` | Normal refresh with the delay option cleared |
| `17_MA01_service-stopped_friendly-message_saved-shipments-kept.png` | Friendly failure with saved records still shown |

**MA-02 (published release):**

| File | Shows |
|---|---|
| `18_MA02_publish-output-and-required-files.png` | Publish output and required files |
| `19_MA02_runtime-bundled_includedFrameworks.png` | `includedFrameworks` match (the error at the bottom only means the app was not running yet) |
| `20_MA02_published-exe-running_process-path-under-publish.png` | Process path inside `publish\win-x64` |
| `21_MA02_refresh-succeeded_5-shipments.png` | Refresh from the published exe, 5 records |
| `22_MA02_exported-csv-opened-in-notepad.png` | Exported CSV with correct escaping |
| `23_MA02_configuration-change-BR-002.png` | Branch read from `appsettings.json` |

**Git history (test-first workflow):**

| File | Shows |
|---|---|
| `G1_baseline-commit-4186e77_pushed.png` | Starting project committed and pushed |
| `G2_before-baseline_only-source-files-staged.png` | Only source files staged (no bin/obj) |
| `G3_tests-committed-first-1fc470a_while-red.png` | Tests committed while still failing |
| `G4_unique-index-present-in-ShipmentDb.png` | Unique index in the database code |
| `G5_commit-message-relabeled-8483a5d.png` | Commit message correction |
| `G7_escape-fix-92310c1-pushed.png` | CSV escaping fix pushed |
| `G8_verification-record-note-7d3d310-pushed.png` | Commit-history note added to this record |
| `G9_error-tests-committed-first-6b5bd3c_while-red.png` | Error-message tests committed while still failing |

## 5. Incomplete work and known issues


- **Clean-machine test not performed.** No Windows x64 PC without .NET was available. The build is self-contained (`includedFrameworks` is present and `coreclr.dll` plus the native SQLite and graphics libraries are in the publish folder), so it should not need .NET installed, but this was not confirmed on such a machine.
- **Package advisory warning.** Restore reports `NU1903` for `Tmds.DBus.Protocol` 0.20.0 (advisory GHSA-xrw6-gwf8-vvr9). It is pulled in by a dependency rather than referenced directly and was not updated in this activity. It does not affect the test results.
- **Published release not in the repository.** `publish/` is excluded by `.gitignore` (commit `3b0ec80`) because of its size. The release is submitted separately as `RouteWatch-win-x64.zip`.

## 6. Notes on commit history

- Commit f6220b0 is labeled as the CSV escaping fix but contains the InTransit summary fix; the CSV escaping fix is commit 92310c1.

## 7. Use of AI assistance

We used Claude (Anthropic) as an assistant during this activity. It explained the test cases, suggested test code and the error-message fix, provided PowerShell scripts and commands, reviewed our screenshots, and drafted this record and the README. We ran every command, observed every result shown above, and reviewed and edited the final text ourselves. The results in this record come from our own test runs and manual checks.
