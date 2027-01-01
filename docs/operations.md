# Running LogisticsAI

## Windows quick start

The [launcher](../Start-Local.ps1) uses the paths in the repository and the default SQL Server LocalDB instance. Run `.\Start-Local.ps1 -Initialize` on first use. It creates the schema in the selected database. Check the connection before running it. Repeat initialization to apply later migrations. An existing admin's password is never overwritten. For normal use run `.\Start-Local.ps1`.

| Variable | Local default | Usage |
|---|---|---|
| ConnectionStrings__Logistics | (localdb)\MSSQLLocalDB, database LogisticsAI | SQL Server connection string. Use trusted authentication where possible. |
| Bootstrap__Email, Bootstrap__Password | No default | First admin only. The launcher prompts if missing. |
| Jwt__Key | Random for each Development process | Set a random key of at least 32 bytes outside Development. Never commit it. |
| Prediction__Url | http://127.0.0.1:8010/ | Private model base URL with trailing slash |
| LOGISTICS_MODEL | ai-service/model.json | Optional path to alternative model weights |
| LOGISTICS_TEST_SQL | LocalDB | Dedicated SQL Server test instance. Tests override the database name. |

When using a named SQL Server instance, set the connection in the API terminal before initializing. For example, on a local development machine with Windows authentication use the following.

```powershell
$env:ConnectionStrings__Logistics = 'Server=localhost\SQLEXPRESS;Database=LogisticsAI;Integrated Security=true;TrustServerCertificate=true'
```

## Sample data

Run the following from the project root against an initialized **development** database. Start the Python service first for real model calls using the synthetic records. The import works alongside a running Debug API.

```powershell
dotnet run --project backend/LogisticsAI.Api -c Release --launch-profile http -- --seed-demo
```

The command adds 12 fictional customers, 8 drivers with accounts, 8 vehicles and 16 shipments originating in Cairo. It also adds a disabled Demo Dispatch manager for attribution. No admin account is created or edited. Email addresses use the reserved .test domain. Driver licenses and vehicle plates begin with DEMO-. All tracking numbers are randomly generated.

| Shipment status | Count |
|---|---:|
| Pending | 2 |
| Assigned | 1 |
| Picked up | 1 |
| In transit | 2 |
| Delayed | 1 |
| Delivered | 8 |
| Cancelled | 1 |

The seven open shipments are scored after the import commits. If scoring stops, use **Run prediction** on an open shipment when the service is available. Five driver and vehicle pairs are occupied. Try assigning the 48 kg shipment or replacing the delayed load with a vehicle rated for at least 1,850 kg.

The disabled dispatcher email is the import marker. Repeating the command skips the batch, preserving any changes made since the first run. A unique-key collision during import rolls back the new records. The command never clears existing data or runs at application startup.

### Testing driver access

The first driver is Omar Samir (`driver1@demo.logistics.test`), initially assigned to the Mansoura shipment. To choose a password on a fresh import, set `Demo__DriverPassword` before running the command. Without it all drivers receive independent random passwords that the command discards. A repeat import never resets passwords.

```powershell
$secret = Read-Host 'Demo driver password (12 to 128 characters)' -AsSecureString
try {
    $env:Demo__DriverPassword = [System.Net.NetworkCredential]::new('', $secret).Password
    dotnet run --project backend/LogisticsAI.Api -c Release --launch-profile http -- --seed-demo
} finally {
    $env:Demo__DriverPassword = $null
    $secret = $null
}
```

Use a separate browser session for driver sign-in to keep your admin session active. The automated `DemoDataTests` scenario checks repeated imports, timeline order, assignment release, capacity, prediction coverage, existing records and driver access.

If the local setup saved a Windows-protected credential at `.local/demo-driver.xml`, the same Windows user on the same machine can retrieve the first driver's password with this PowerShell command from the project root. The file is ignored by Git. The import command itself never writes credentials to disk.

```powershell
(Import-Clixml .\.local\demo-driver.xml).GetNetworkCredential().Password
```

## Run services separately

Start each command group in a separate terminal from the repository root. The server addresses are configured for local development. The Python application uses the standard library and the checked-in demonstration model.

```powershell
python ai-service/service.py
```

For the API, the first block initializes a new database from user input. Skip that block after setup. On a non-Windows host configure a reachable SQL Server instead of LocalDB.

```powershell
$env:Bootstrap__Email = Read-Host 'First administrator email'
$secret = Read-Host 'First administrator password' -AsSecureString
$env:Bootstrap__Password = [System.Net.NetworkCredential]::new('', $secret).Password
try {
    dotnet run --project backend/LogisticsAI.Api --launch-profile http -- --initialize
} finally {
    $env:Bootstrap__Email = $null
    $env:Bootstrap__Password = $null
    $secret = $null
}
```

```powershell
dotnet run --project backend/LogisticsAI.Api --launch-profile http
```

```powershell
npm.cmd --prefix frontend ci
npm.cmd --prefix frontend run dev
```

On non-Windows hosts use `npm` in place of `npm.cmd`. Check [Python health](http://127.0.0.1:8010/health), [OpenAPI](http://localhost:5281/openapi/v1.json) and [React](http://localhost:5173). Only the React origin is needed in the browser. Vite proxies /api to the backend. Public tracking polls for status changes and does not collect GPS coordinates.

## Troubleshooting

| Symptom | Checks |
|---|---|
| Launcher exits or port is busy | Run each service in its own terminal to see startup logs. Check ports 8010, 5281 and 5173. |
| Sign-in fails after setup | Check the initialized database, active account, email and password. Development tokens expire on API restart by default. |
| SQL Server connection failure | Check the account's access, SQL Server instance and database name. On Windows run `sqllocaldb info`. |
| No driver appears | Create a Driver user, register its driver profile and check both activation flags and current assignments. |
| No vehicle appears | Check active status, assignment and capacity in kg. |
| Conflict on a saved form | Refresh the detail page and review the current assignment and version before retrying. |
| No prediction | Check the health endpoint and URL. Use Run prediction on an open shipment. |
| HTTP 429 | Wait for the one-minute request window to reset. |

## Deployment checklist

* Build the API with `dotnet publish backend/LogisticsAI.Api -c Release` and the React bundle with `npm --prefix frontend run build`. Serve frontend/dist from a static host with /api routed to ASP.NET Core on the same HTTPS origin.
* Install a patched .NET 11 hosting runtime. Set the Production environment and provide a signing key and a SQL Server connection from a secret store. Use a trusted server certificate. The Development connection string is local only.
* Use an isolated migration identity for initialization, then supply a restricted application identity for normal use. Review migrations and test backups and restores on staging before deploying. Never run integration tests against production.
* Enforce HTTPS and appropriate client IP handling at the hosting boundary. The in-process limiter uses the remote connection IP. Configure proxy-level limits when a reverse proxy shares a single origin IP. Avoid logging authorization headers, contact data and full tracking URLs.
* Keep the Python endpoint private and use a production WSGI host. Replace the demo model only after evaluating real historical data. Monitor failed predictions and error rates independently from delivery status.
* The MVP has no self-service password reset, customer login, live GPS, notifications or cloud deployment. Review credential recovery, observability, load and retention requirements before production use.

## Branch workflow

Development started from `develop` at `a99b7c7`. The local feature and fix branches are stacked. Each named branch contains its own commit and the earlier changes it depends on. Use `git log --oneline --decorate develop..HEAD` to review the stack. Review an individual change with `git show <branch>`. Use the combined branch for full testing. The original develop and main branches have not been advanced.
