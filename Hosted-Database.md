# One hosted database, local APIs

Use a [Neon Free](https://neon.com/pricing) project for fictional data. Each laptop runs its own API on localhost but reads and writes the same database. No Git, Docker, or API deployment is needed. Habits belong to the subject of the validated token. This is demo isolation, not production identity: anyone who controls a laptop's signing key can issue a token as either demo user, and database credentials grant direct data access. Keep the API on localhost.

## Upgrade only if the habits table has no Owner column

Skip this section for a new database or one that already has an `Owner` column. For an older schema, stop the API on all laptops and run [upgrade-habit-ownership.sql](./upgrade-habit-ownership.sql) **once** in the Neon SQL Editor. The upgrade assigns existing habits to `Demo A` without changing their IDs or check-ins. Do not rerun the fresh setup script.

## Once, in your Neon account

1. Sign in to the [Neon console](https://console.neon.tech), choose the Free plan, and create a dedicated project called `habitcheck` in a nearby region.
2. In the SQL Editor for the project's default branch and database, run [setup-postgres.sql](./setup-postgres.sql) **once**, on an empty database. It creates two tables, enforces one check-in per habit per date, and inserts the fictional reading habit. Do not repeat this on each laptop.
3. Click **Connect**. Note the host, database and role for this same branch. Use the .NET/Npgsql connection format shown below, not a `postgresql://` URL. Do not paste credentials into chat or put them in the project.

## On each laptop

From the project folder in PowerShell, run:

```powershell
$secret = Read-Host 'Paste the Npgsql connection string' -AsSecureString
$env:ConnectionStrings__HabitCheck = [System.Net.NetworkCredential]::new('', $secret).Password
dotnet run --project .\HabitCheck.Api --launch-profile http -- --Storage=Postgres
```

Connection string format (replace the placeholders privately in a password manager):

```text
Host=<Neon hostname>;Database=<database>;Username=<role>;Password=<password>;SSL Mode=VerifyFull
```

The API enforces TLS certificate and hostname verification. The secret is in the running process environment, not in the project or command history. After stopping the API, close the shell or run `Remove-Item Env:\ConnectionStrings__HabitCheck`.

## Run the API in Docker instead

From the project root, build the API image (no database credentials required):

```powershell
docker build -t habitcheck-api:local .\HabitCheck.Api
```

Set `ConnectionStrings__HabitCheck` using the private prompt above, but skip `dotnet run`. If a local API is already using port 5199, stop it first. Generate the Demo A token as shown below **before** starting the container so the local signing key exists. Mount only this project's development secrets file, read-only:

```powershell
$keys = Join-Path $env:APPDATA 'Microsoft\UserSecrets\06a2af8c-0076-41db-8c97-8b3d1d61c815\secrets.json'
docker run --rm --name habitcheck-api -p 127.0.0.1:5199:8080 `
  -e Storage=Postgres -e ConnectionStrings__HabitCheck -e ASPNETCORE_ENVIRONMENT=Development `
  --mount "type=bind,source=$keys,target=/home/app/.microsoft/usersecrets/06a2af8c-0076-41db-8c97-8b3d1d61c815/secrets.json,readonly" `
  habitcheck-api:local
```

Use the authenticated GET below in the token terminal. This runs only the API; do not start Compose or rerun SQL for Neon. Use a trusted local Docker engine: anyone with Docker access can inspect container environment variables. Stop with Ctrl+C, then clear the connection string from the shell.

## Verify shared storage

### View habits in a browser

With the updated API running, open <http://localhost:5199/>. In a separate PowerShell terminal in the project folder, copy a short-lived token straight to your clipboard:

```powershell
dotnet user-jwts create --project .\HabitCheck.Api --name "Demo A" --audience habitcheck-local --valid-for 10m --output token | Set-Clipboard
```

Paste it into **Short-lived demo token** and choose **Show my habits**. Viewing the list does not change anything. Choose **Check in today** on a habit to save your browser's local calendar date for that habit. A repeated check-in does not add a second entry. Clear the clipboard with `Set-Clipboard -Value ''` after pasting. Refresh to clear the displayed history and token. If Docker still serves the old API, rebuild the image and recreate the container using the steps above.

After loading your habits, enter a **New habit name** and select **Add habit**. The new habit appears immediately with no recorded check-ins. Names are limited to 100 characters and cannot be blank.

### Verify from PowerShell

On each laptop, from the project root, generate a short-lived development token in a second PowerShell terminal:

```powershell
$token = dotnet user-jwts create --project .\HabitCheck.Api --name "Demo A" --audience habitcheck-local --valid-for 1h --output token
Invoke-RestMethod http://localhost:5199/api/habits -Headers @{Authorization = "Bearer $token"}
```

Restart the API under the `http` development launch profile after first setting up the token. Without the header, the same request should return `401 Unauthorized`. Generate tokens locally on each laptop; do not copy signing keys or paste tokens into source files. For the VS Code REST Client [HTTP examples](./HabitCheck.Api/HabitCheck.Api.http), supply `HABITCHECK_TOKEN` in the extension process environment.

Create a fictional habit on laptop A. Read the habits on laptop B in Postgres mode with the **same branch and database** and its own local `Demo A` token. The new habit and its ID should match. Restarting either API should not remove it. Repeat the token command with `--name "Demo B"`: that participant should initially see an empty list and receive 404 when requesting another participant's habit or check-ins.

Starting without `--Storage=Postgres` uses a fresh in-memory demo by default. A connection string by itself does not enable hosted writes. The hosted database is not used by the normal test command.
