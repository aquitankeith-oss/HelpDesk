# HelpDesk

An IT help desk ticketing system, built for the Software Testing (TESTQUA) finals
project.

- **App:** ASP.NET Core MVC (.NET 10), Entity Framework Core with MySQL 8,
  ASP.NET Core Identity, Razor views
- **Roles:** Employee, Technician, Administrator
- **Automated tests:** Playwright for .NET with NUnit (25 end-to-end tests)

## Repository layout

| Path | Contents |
|---|---|
| `HelpDesk/` | The web application |
| `HelpDesk.Tests/E2E/Tests/TestPlan/` | The 25 automated tests (one file per feature) |
| `HelpDesk.Tests/E2E/Pages/` | Page objects used by the tests |
| `docs/` | Test plan document (Word and PDF) |
| `E2E-TESTING.md` | Detailed steps for running the tests without filling the real database |
| `watch.runsettings` | Optional: shows the browser in slow motion while tests run |

## Test suite

5 features, 5 test cases each:

| Feature | Test class | Test cases |
|---|---|---|
| F-01 Admin Ticket Oversight | `F01_AdminTicketOversightTests` | TC-01 to TC-05 |
| F-02 Ticket Submission | `F02_TicketSubmissionTests` | TC-06 to TC-10 |
| F-03 Requester Ticket Management | `F03_RequesterTicketManagementTests` | TC-11 to TC-15 |
| F-04 Technician Ticket Handling | `F04_TechnicianTicketHandlingTests` | TC-16 to TC-20 |
| F-05 Admin User Management | `F05_AdminUserManagementTests` | TC-21 to TC-25 |

Each test has a `[Description("TC-xx: ...")]` and a `[Category("F-0x")]`, so
Test Explorer can group them by feature.

## Running from a fresh clone

### Requirements

- .NET 10 SDK
- MySQL 8.0 Server
- PowerShell 7 (`pwsh`), only for installing the Playwright browsers

### 1. Set the database connection

The connection string is stored in User Secrets, not in the repository. From
the repository folder:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=helpdesk_db;User=root;Password=YOUR_MYSQL_PASSWORD;" --project HelpDesk
```

### 2. Build

```powershell
dotnet build HelpDesk.slnx
```

### 3. Start the app

From Visual Studio (F5) or:

```powershell
dotnet run --project HelpDesk --launch-profile https
```

The app runs at https://localhost:7297. On the first start in Development it
creates the database, applies the migrations and adds the demo accounts
automatically. No manual migration step is needed.

Demo accounts (development seed data only, password `Demo@12345`):

| Role | Email |
|---|---|
| Administrator | `admin@helpdesk.com` |
| Technician | `technician@helpdesk.com` |
| Employee | `employee@helpdesk.com` |
| Employee | `emp2@helpdesk.local` |

### 4. Install the Playwright browsers (once)

```powershell
pwsh HelpDesk.Tests/bin/Debug/net10.0/playwright.ps1 install
```

### 5. Run the tests

The tests drive a real browser against the running app, so **start the app
first**. To keep test data out of the normal database, start the app in E2E
mode, which uses a separate `helpdesk_e2e` database:

```powershell
$cs = (dotnet user-secrets list --project HelpDesk) -replace '^ConnectionStrings:DefaultConnection = ',''
$env:ConnectionStrings__DefaultConnection = $cs -replace '(?i)Database=[^;]*','Database=helpdesk_e2e'
$env:HelpDeskE2E = 'true'
dotnet run --project HelpDesk --launch-profile https
```

Then, in a second window:

```powershell
dotnet test HelpDesk.Tests
```

or use **Test > Test Explorer > Run All** in Visual Studio.

See [E2E-TESTING.md](E2E-TESTING.md) for the full explanation, how to reset the
databases, watching the tests in slow motion, and troubleshooting.

## Test plan

The test plan is in [`docs/HelpDesk_Test_Plan.docx`](docs/HelpDesk_Test_Plan.docx),
with a PDF copy in [`docs/HelpDesk_Test_Plan.pdf`](docs/HelpDesk_Test_Plan.pdf).
