# E2E test database setup

The browser tests must run against a disposable MySQL database, not the database used by the normal HelpDesk application. The `https-e2e` launch profile enables this mode.

## One-time setup

1. Create a separate empty MySQL database named `helpdesk_e2e` using MySQL Workbench or your preferred MySQL client:

   ```sql
   CREATE DATABASE helpdesk_e2e;
   ```

2. Add a separate E2E connection string to the HelpDesk project's User Secrets. Replace the server, username, and password with the same local MySQL connection details you use for development:

   ```powershell
   dotnet user-secrets set "ConnectionStrings:E2EConnection" "Server=localhost;Port=3306;Database=helpdesk_e2e;User=YOUR_USER;Password=YOUR_PASSWORD;" --project HelpDesk/HelpDesk.csproj
   ```

   Keep the existing `ConnectionStrings:DefaultConnection` secret unchanged. The E2E profile reads only `E2EConnection`.

3. In Visual Studio, select the `https-e2e` launch profile for the HelpDesk project and start it with Ctrl+F5. On startup, EF Core applies the existing migrations to `helpdesk_e2e` and the development demo users are seeded there.

4. Run the E2E tests:

   ```powershell
   dotnet test HelpDesk.Tests/HelpDesk.Tests.csproj
   ```

## Safety behavior

- The E2E profile sets `HelpDeskE2E=true`.
- The application refuses to start in E2E mode unless the selected connection string points to a database named exactly `helpdesk_e2e` and the environment is Development.
- The E2E app adds the `X-HelpDesk-E2E: isolated` response header.
- The shared browser-test setup checks that header before tests can run. Starting the ordinary `https` profile will therefore cause the E2E suite to stop instead of modifying the normal database.
- Normal application launches continue to use `ConnectionStrings:DefaultConnection`.

## Existing test-created categories

This change prevents future E2E runs from adding test records to the normal application database. It does not automatically delete the existing `InUse <token>` or `Revive <token>` rows. Before removing those rows from the normal database, check whether any tickets reference them; categories in use must be retained or deactivated rather than deleted.

The current `development` branch contains E2E test suites F01–F05, and those suites do not create ticket categories. No category-management E2E test class is present in that branch at this time.
