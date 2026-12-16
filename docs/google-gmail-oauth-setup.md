# Per-admin Gmail replies

HelpDesk sends visitor replies through the Gmail account connected by the currently signed-in administrator. Each administrator connects their own account from **Account Settings → Reply Email Account**.

## Google Cloud setup

1. Open the [Google Cloud Console](https://console.cloud.google.com/) and create or select a project for HelpDesk.
2. Enable the **Gmail API** for that project.
3. Configure the OAuth consent screen. For local testing, use External and add each administrator's Google account as a test user if the app is in Testing.
4. Create an OAuth client ID with application type **Web application**.
5. Add the authorized redirect URI that matches the URL used to open HelpDesk:
   - HTTPS launch profile: `https://localhost:7297/GoogleMailConnection/Callback`
   - HTTP launch profile: `http://localhost:5122/GoogleMailConnection/Callback`
   - Production: `https://YOUR-HELPDESK-DOMAIN/GoogleMailConnection/Callback`
6. Copy the OAuth client ID and client secret. Do not commit either value to the repository.

The integration requests only `gmail.send` and `userinfo.email`. Google returns the connected account's verified email address; HelpDesk stores that address and a Data Protection-encrypted refresh token on the corresponding administrator record.

## Configure local secrets

Run these commands from the directory containing `HelpDesk.csproj`:

```powershell
dotnet user-secrets set "GoogleOAuth:ClientId" "YOUR_GOOGLE_CLIENT_ID"
dotnet user-secrets set "GoogleOAuth:ClientSecret" "YOUR_GOOGLE_CLIENT_SECRET"
```

Then start HelpDesk with the HTTPS launch profile:

```powershell
dotnet run --launch-profile https
```

Open **Account Settings**, select **Connect Gmail**, and authorize the Google account that this administrator should use for visitor replies.

## Deployment notes

- Set `GoogleOAuth:ClientId` and `GoogleOAuth:ClientSecret` as environment variables or through the deployment secret manager. Never place production credentials in `appsettings.json`.
- Register the exact production callback URI in the Google OAuth client.
- Persist and protect the ASP.NET Core Data Protection key ring across restarts and across all application instances. The database stores encrypted refresh tokens, and losing the key ring makes existing connections unreadable.
- Apply the EF Core migration `20261216120000_AddAdminGoogleMailConnections` before deploying the application code.
- Gmail OAuth verification and publishing requirements depend on the Google consent-screen audience and deployment. Testing-mode projects must add each test administrator as a test user; public use may require Google's verification process.

Disconnecting removes the stored token from HelpDesk and asks Google to revoke it. Visitor replies are sent only when the currently authenticated administrator has a connected Gmail account.
