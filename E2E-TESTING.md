# Running the Automated Tests Without Filling the Real Database

The 25 Playwright tests create tickets and users through the app. If the app is
started from Visual Studio, that test data goes into your real database
(`helpdesk_db`). These steps keep test data in a separate database
(`helpdesk_e2e`) instead.

Everything here is **local to your own computer**. Each group member has their own
MySQL database and must follow these steps on their own machine.

---

## Before you start

You need:

- MySQL 8.0 running (Windows service `MySQL80`).
- Your connection string saved in User Secrets (right-click the **HelpDesk**
  project > **Manage User Secrets**). It should look like:

  ```json
  {
    "ConnectionStrings": {
      "DefaultConnection": "Server=localhost;Port=3306;Database=helpdesk_db;User=root;Password=YOUR_PASSWORD;"
    }
  }
  ```

- Playwright browsers installed once (from the repo folder, after building):

  ```powershell
  pwsh HelpDesk.Tests/bin/Debug/net10.0/playwright.ps1 install
  ```

---

## Part 1: Clean up your real database (optional, one time)

Do this only if your database is full of old test data.

1. **Stop the app** in Visual Studio (Shift+F5).

2. **Back up the database first.** In PowerShell:

   ```powershell
   New-Item -ItemType Directory -Force "$env:USERPROFILE\Documents\HelpDesk-DB-Backups"
   & "C:\Program Files\MySQL\MySQL Server 8.0\bin\mysqldump.exe" -u root -p --databases helpdesk_db --result-file="$env:USERPROFILE\Documents\HelpDesk-DB-Backups\helpdesk_db-backup.sql"
   ```

   Enter your MySQL password when asked.

3. **Delete the database.** In MySQL Workbench, run:

   ```sql
   DROP DATABASE helpdesk_db;
   ```

4. **Start the app from Visual Studio** (F5 or Ctrl+F5). On startup the app
   rebuilds the database by itself:
   - all tables
   - the 7 categories, priorities, statuses and departments
   - the 4 demo accounts (password `Demo@12345`):
     `admin@helpdesk.com`, `technician@helpdesk.com`,
     `employee@helpdesk.com`, `emp2@helpdesk.local`

   There are no tickets and no other users after this.

> To undo the reset, restore the backup in MySQL Workbench
> (**Server > Data Import > Import from Self-Contained File**).

---

## Part 2: Run the tests (every time)

### 1. Stop the app in Visual Studio

Press **Shift+F5**. Both ways of starting the app use port 7297, so only one can
run at a time.

### 2. Start the app in E2E mode

Open PowerShell in the repo folder (the one with `HelpDesk.slnx`) and run:

```powershell
$cs = (dotnet user-secrets list --project HelpDesk) -replace '^ConnectionStrings:DefaultConnection = ',''
$env:ConnectionStrings__DefaultConnection = $cs -replace '(?i)Database=[^;]*','Database=helpdesk_e2e'
$env:HelpDeskE2E = 'true'
dotnet run --project HelpDesk --launch-profile https
```

What this does:

- reads your normal connection string from User Secrets
- points it at the `helpdesk_e2e` database instead of `helpdesk_db` (for this
  window only; your User Secrets are not changed)
- turns on E2E mode, which refuses to start unless the database is `helpdesk_e2e`

The first time, the app creates `helpdesk_e2e` and the demo accounts by itself.
Wait until you see `Now listening on: https://localhost:7297`. **Keep this window
open** while testing.

### 3. Run the tests

In Visual Studio: **Test > Test Explorer > Run All**. All 25 should pass.

Or from a second PowerShell window:

```powershell
dotnet test HelpDesk.Tests
```

To watch the browser while the tests run, select `watch.runsettings`
(**Test > Configure Run Settings > Select Solution Wide runsettings File**).

### 4. Stop the E2E app

Press **Ctrl+C** in the PowerShell window from step 2. You can now start the app
from Visual Studio again.

---

## Which database gets the test data?

| How the app was started | Test data goes to |
|---|---|
| Visual Studio (F5 / Ctrl+F5) | `helpdesk_db`, the real database ❌ |
| The E2E PowerShell commands above | `helpdesk_e2e`, the test database ✅ |

Test Explorer does not choose the database. The running app does.

---

## Cleaning the test database

`helpdesk_e2e` can be deleted at any time. With the E2E app stopped, run this in
MySQL Workbench:

```sql
DROP DATABASE helpdesk_e2e;
```

It is rebuilt the next time you start the app in E2E mode.

---

## Troubleshooting

| Problem | Fix |
|---|---|
| `Failed to bind to address https://127.0.0.1:7297: address already in use` | Another copy of the app is running. Stop it in Visual Studio (Shift+F5) or press Ctrl+C in the E2E PowerShell window. |
| Tests fail immediately with `Cannot reach the site` | The app is not running. Do Part 2, step 2 first. |
| `E2E mode requires Database=helpdesk_e2e` | The connection string was not changed. Run all 4 lines of step 2 in the same PowerShell window. |
| `Connection string 'DefaultConnection' was not found` | Your User Secrets are missing. See "Before you start". |
