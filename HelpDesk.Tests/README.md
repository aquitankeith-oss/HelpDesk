# HelpDesk end-to-end tests

The tests in this project use Playwright to drive a real browser against a running HelpDesk application. They create and update users and tickets, so **never point them at your normal development or production database**.

## Requirements
- .NET 10 SDK
- MySQL 8.x
- PowerShell 7 (`pwsh`) for installing Playwright browsers

## 1. Prepare a disposable test database
Create a separate database in MySQL:
```sql
CREATE DATABASE helpdesk_e2e;
```
Do not use the regular `helpdesk` database.

## 2. Start HelpDesk in E2E mode
Open a terminal at the repository root. Set a connection string that explicitly uses `helpdesk_e2e`, then start the dedicated E2E launch profile.

PowerShell:
```powershell
$env:ConnectionStrings__DefaultConnection = "Server=localhost;Port=3306;Database=helpdesk_e2e;User=YOUR_USER;Password=YOUR_PASSWORD;"
dotnet run --project HelpDesk/HelpDesk.csproj --launch-profile E2E
```

Bash:
```bash
export ConnectionStrings__DefaultConnection='Server=localhost;Port=3306;Database=helpdesk_e2e;User=YOUR_USER;Password=YOUR_PASSWORD;'
dotnet run --project HelpDesk/HelpDesk.csproj --launch-profile E2E
```

The E2E launch profile sets the Development environment and enables the application's E2E safety check. Startup applies EF Core migrations and seeds the demo accounts. The app refuses E2E mode unless the database name is exactly `helpdesk_e2e`.

Demo accounts use the password `Demo@12345`:
- `admin@helpdesk.com`
- `technician@helpdesk.com`
- `employee@helpdesk.com`
- `emp2@helpdesk.local`

Keep this application terminal running while tests execute.

## 3. Install the Playwright browser
In a second terminal at the repository root:
```powershell
dotnet build HelpDesk.slnx
pwsh HelpDesk.Tests/bin/Debug/net10.0/playwright.ps1 install chromium
```
On Linux CI or a fresh Linux machine, install browser system dependencies too:
```bash
pwsh HelpDesk.Tests/bin/Debug/net10.0/playwright.ps1 install --with-deps chromium
```

## 4. Run the tests
PowerShell:
```powershell
$env:BASE_URL = "http://localhost:5122"
dotnet test HelpDesk.Tests/HelpDesk.Tests.csproj --logger "console;verbosity=normal"
```
Bash:
```bash
BASE_URL=http://localhost:5122 dotnet test HelpDesk.Tests/HelpDesk.Tests.csproj --logger "console;verbosity=normal"
```
You can also run the suite from Visual Studio Test Explorer after starting the app with the E2E launch profile.

The test base class checks the `X-HelpDesk-E2E: isolated` response header before allowing the suite to proceed. If it is missing, the app was not started in E2E mode and the tests stop before changing any data.

## Notes
- The suite is browser-based; the website must be running before tests start.
- The tests create records and do not currently reset the database between individual test cases. Use only the disposable `helpdesk_e2e` database.
- Set `BASE_URL` if the application is hosted at a different address.