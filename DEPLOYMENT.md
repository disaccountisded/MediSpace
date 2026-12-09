# Deploy to MonsterASP.NET

This ASP.NET Core MVC app uses SQL Server in production and SQLite only for local development. MonsterASP runs ASP.NET Core on IIS and supplies MSSQL databases. The app applies EF Core migrations when it starts; do not set `AUTO_MIGRATE=false` for a new database.

## 1. Create the website and database

1. Create a MonsterASP.NET account and add a website in the Control Panel. The project currently targets .NET 9, which MonsterASP supports, but Microsoft support for .NET 9 ended on November 10, 2026. For a new production deployment, upgrade the project to .NET 10 LTS first; update the target framework and EF Core packages together. If deploying the current code as-is, select .NET 9 in the host settings.
2. Create an MSSQL database on the same hosting plan as the website.
3. In **Databases** → your database → **Users**, copy the **Local access** connection string. Use Local access for an app hosted on MonsterASP; the Remote access string is for connections from your computer or another host.

## 2. Add website environment variables

In **Websites** → your website → **Scripting** → **Environment variables**, add these values and restart the application after saving:

| Name | Value |
|---|---|
| `DatabaseProvider` | `SqlServer` |
| `ConnectionStrings__DefaultConnection` | The database's Local access connection string from the Control Panel |
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `Admin__Name` | Your administrator's display name |
| `Admin__Email` | Your administrator's sign-in email |
| `Admin__Password` | A new, strong, unique password |

The connection string should be copied from MonsterASP, not guessed. It will look similar to `Server=...;Database=...;User Id=...;Password=...;Encrypt=True;TrustServerCertificate=True;MultipleActiveResultSets=True;`. Keep it and the admin password out of source control and screenshots. Do not configure the production provider as SQLite.

The admin account is created only when the app starts and finds the configured email/password. Set these values before the first start. Later changing `Admin__Password` does not reset an existing account's password.

Cookie and antiforgery keys are stored in `App_Data/keys` under the deployed application directory. Ensure the app can write to this directory and do not delete it during deployments; retaining these keys keeps users signed in and form tokens valid across restarts.

## 3. Publish from Visual Studio

1. In the MonsterASP Control Panel, open **Websites** → your website → **Deploy**.
2. Enable **WebDeploy**, then download that website's publish profile (`.publishSettings`). Keep the profile private; it contains deployment credentials.
3. In Visual Studio, right-click `MultiMediaRoomReservationSystem.csproj` → **Publish** → **Import profile**, and select the downloaded profile.
4. Publish. The output must go to the website root (`wwwroot` on the host), not into an extra nested folder. Web Deploy produces the required `web.config` automatically.
5. Open **Scripting** and confirm the ASP.NET Core hosting model is **InProcess** (the host's recommended setting), then restart the website if needed.

You can alternatively run `dotnet publish -c Release` and upload the *contents* of the publish folder into the website's `wwwroot` using FTP/SFTP. Do not upload source code or `appsettings.Development.json` as a substitute for a published output.

## 4. Verify the deployment

1. Visit `https://<your-site>/health`; expect `healthy`.
2. Visit `https://<your-site>/health/database`; expect `connected` and `SqlServer`.
3. Register a user, sign in, and submit a test reservation with a supported request-letter file (PDF, Word, JPG, or PNG, maximum 5 MB). Then sign in as the configured administrator and verify the request appears.

The hosted database starts empty unless you explicitly import existing data. The SQLite `reservation.db` used locally is not automatically copied or converted to SQL Server.

## If the site or submission fails

- If the site does not start, open **Websites** → your website → **Logs** → **ASP.NET Core debug** in the Control Panel. Enable it temporarily, restart/reload the log, inspect the first exception, then disable debug logging.
- If `/health` works but `/health/database` fails, re-copy the **Local access** connection string and check the database/user are on the same plan and that the values above were saved before restarting.
- If both health checks work but posting a reservation fails, check the application logs for EF migration/schema or database write errors. Confirm startup migration has not been disabled and check the host's database/storage limits.
- If login or form submissions fail after an app restart, confirm `DataProtection__KeysPath` points to the host's private folder and the app can write there.
- Use MonsterASP's **Event log** and **HTTP platform log** for IIS/hosting errors. Turn off ASP.NET Core debug logging when finished because it consumes storage and can reduce performance.

MonsterASP guides: [publish from Visual Studio](https://help.monsterasp.net/websites/deploy/visual-studio), [MSSQL connection strings](https://help.monsterasp.net/databases/mssql/connection-string), [environment variables](https://help.monsterasp.net/websites/configuration/environment-variables), and [ASP.NET Core debug logging](https://help.monsterasp.net/troubleshooting/logs/aspnet-core-debug-logging).

## Local development

The checked-in `appsettings.Development.json` uses SQLite. Local admin credentials can be supplied through user secrets, for example:

```powershell
dotnet user-secrets set "Admin:Name" "Your Name"
dotnet user-secrets set "Admin:Email" "you@example.com"
dotnet user-secrets set "Admin:Password" "Use-A-Unique-Development-Password"
```

## Railway (optional)

The Dockerfile and `railway.json` are for Railway, not MonsterASP. Railway requires `ConnectionStrings__DefaultConnection` to contain a Remote access string for the MonsterASP SQL Server and needs its own environment setup. MonsterASP does not run Docker containers for website deployments.
