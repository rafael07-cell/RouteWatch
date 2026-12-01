# RouteWatch

## Performance Task 6

**ITSD 81 – Desktop Application Development**

**Prepared by:**

Deniel Bern M. Miasco

Rafael Sofian O. Guipetacio



---

# Part A – Overview

RouteWatch is a Windows desktop app for monitoring a branch's shipments. It refreshes shipment data from the HubLink service, saves it in a local SQLite database, and keeps saved records available when the service is offline. Shipments can be filtered by status and exported to CSV.

---

# Part B – Solution Structure

| Project | Responsibility |
|---|---|
| `RouteWatch.Core` | Shipment model, service client, local storage, CSV export |
| `RouteWatch.Desktop` | Desktop user interface (Avalonia) |
| `RouteWatch.Tests` | Automated tests (TC-01 to TC-08 and error-message tests) |

---

# Part C – Requirements and Setup

**Requirements**

- Windows x64
- .NET 10 SDK (to build and test; not needed to run the published release)
- HubLink local server from the PT6 package (to refresh from the service)

**Starting the HubLink service**

Open the `HubLink-Local-Server` folder from the PT6 package and run `Start-HubLink.cmd`. Wait for `Now listening on: http://127.0.0.1:5080` and keep the window open. If port 5080 is busy, use `Start-HubLink-5081.cmd` and enter `http://127.0.0.1:5081` in the app.

---

# Part D – Building and Running the Application

```powershell
dotnet build RouteWatch.sln
dotnet run --project RouteWatch.Desktop
```

1. Check the **Service address** and **Branch code** (defaults: `http://127.0.0.1:5080`, `BR-001`).
2. Click **Refresh from service** to download and save the branch's shipments.
3. Click **Load saved** to show saved records without contacting the service.
4. Use the **Status** filter and **Export CSV** to export the displayed rows.

The **Use delay test (MA-01)** option calls a deliberately slow endpoint to check that the window stays responsive. Untick it for normal use.

---

# Part E – Automated Tests

```powershell
dotnet test RouteWatch.sln
```

**Result:** 33 total, 33 passed, 0 failed.

| Case | What it verifies | Tests |
|---|---|---|
| TC-01 | Valid response for the selected branch is stored; another branch's data is rejected | 3 |
| TC-02 | Unsuccessful HTTP status is reported as a failure and saved records are kept | 2 |
| TC-03 | Invalid JSON is reported as a failure and saved records are kept | 1 |
| TC-04 | Repeated refresh creates no duplicates; database rejects duplicate branch + tracking number | 5 |
| TC-05 | Queries, filters and summaries use only the selected branch | 3 |
| TC-06 | Each status filter shows only matching rows while summary counts stay complete | 7 |
| TC-07 | CSV header, row order and escaping of commas, quotes and line breaks | 5 |
| TC-08 | Saved records survive a new session on the same database file | 3 |
| Extra | Friendly error messages for timeout and unreachable service | 3 |
| Harness | Fake HTTP handler returns its configured reply | 1 |

Each group of tests was committed while failing, then fixed. The full defect and fix history is in the [Test and Verification Record](docs/VERIFICATION.md).

![All 33 tests passing](docs/evidence/14_ErrorMessages_GREEN-after-fix_33-passed_0-failed.png)

---

# Part F – Manual Acceptance

**MA-01 – Responsive external operations**

During the 10-second delay test, the app shows a loading message, disables overlapping actions, and the window stays responsive. When the service is stopped, the app shows a friendly message and keeps the saved shipments on screen without presenting them as new.

![Delay test in progress](docs/evidence/15_MA01_delay-test-in-progress_buttons-disabled_dropdown-open.png)

![Service unavailable](docs/evidence/17_MA01_service-stopped_friendly-message_saved-shipments-kept.png)

**MA-02 – Self-contained release**

The published exe runs from `publish\win-x64` outside Visual Studio, refreshes 5 shipments, exports a correctly escaped CSV, and reads its starting branch from `appsettings.json`.

![Published exe process path](docs/evidence/20_MA02_published-exe-running_process-path-under-publish.png)

![Exported CSV](docs/evidence/22_MA02_exported-csv-opened-in-notepad.png)

---

# Part G – Publishing and Configuration

**Publishing a self-contained release**

```powershell
dotnet publish .\RouteWatch.Desktop\RouteWatch.Desktop.csproj -c Release -r win-x64 --self-contained true -o .\publish\win-x64
```

Run `publish\win-x64\RouteWatch.Desktop.exe`. The .NET runtime is included, so the target PC does not need .NET installed. The `publish/` folder is excluded from Git, and the release is submitted separately as `RouteWatch-win-x64.zip`.

**Configuration**

`appsettings.json`, next to the exe, sets the starting values:

```json
{
  "ApiBaseAddress": "http://127.0.0.1:5080",
  "DefaultBranch": "BR-001"
}
```

**Local data**

Saved shipments are stored in `%LOCALAPPDATA%\RouteWatch-Student\shipments.db`. Delete this file to start with an empty database.

---

# Project Status

| Part | Description | Status |
|---|---|---|
| TC-01 to TC-08 | Automated tests | ✅ Done |
| Extra | Friendly error-message tests and fix | ✅ Done |
| MA-01 | Responsive external operations | ✅ Done |
| MA-02 | Self-contained release | ✅ Done |
| Docs | README and Test and Verification Record | ✅ Done |

**Build status:** Solution builds successfully across all 3 projects (Core, Desktop, Tests).

**Test status:** 33 of 33 tests pass.

**Known limitations:** The release was not tested on a PC without .NET installed. Restore shows a `NU1903` advisory warning for the `Tmds.DBus.Protocol` dependency. Details are in the [Test and Verification Record](docs/VERIFICATION.md).

**AI assistance:** Claude (Anthropic) was used as an assistant for test code, the error-message fix, scripts and documentation drafts. Details are in section 7 of the [Test and Verification Record](docs/VERIFICATION.md).

**Git history:** Tests were committed while failing before each fix, covering HTTP status handling, invalid JSON, upsert and unique index, branch filtering, the InTransit summary, CSV escaping, friendly error messages, the publish-folder ignore rule and documentation.
