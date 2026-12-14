# HabitCheck
[![CI](https://github.com/robbiejung6/HabitCheck/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/robbiejung6/HabitCheck/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-4169E1)
![Docker](https://img.shields.io/badge/Docker-1266AB)
![Playwright](https://img.shields.io/badge/Playwright-247A35)

HabitCheck is a full-stack habit tracking application built with ASP.NET Core, PostgreSQL, and Docker. It enables users to create habits, record daily check-ins, and review their completion history. The application features JWT authentication, user-level data isolation, and automated integration and end-to-end testing through GitHub Actions.

| New habit | After selecting **Check in today** |
| --- | --- |
| ![Walk after lunch with no check-ins yet](docs/screenshots/new-habit.png) | ![Walk after lunch with one check-in confirmed for December 8, 2026](docs/screenshots/checked-in.png) |

## What to show in a demo

1. Open **My Habits** as **Demo A**. In the in-memory demo, **Read for 20 minutes** already has a check-in for January 5, 2026.
2. Add **Walk after lunch**. Its empty history shows that creating a habit does not mark it complete.
3. Click **Check in today** twice. The habit shows one entry for the browser's local calendar date, not two.
4. Load the page with a **Demo B** token. Demo A's habits disappear: the API checks ownership, even if a caller knows another habit's ID.

## Run it locally

Install the **.NET 10 SDK** and open a terminal in the project root. The default demo needs no Docker, database account, or connection string.

**1. Copy a short-lived Demo A token.** Use the command for your terminal. It copies the token without printing it.

**macOS Terminal**
```bash
dotnet user-jwts create --project ./HabitCheck.Api --name "Demo A" --audience habitcheck-local --valid-for 10m --output token | pbcopy
```

**Windows PowerShell**
```powershell
dotnet user-jwts create --project .\HabitCheck.Api --name "Demo A" --audience habitcheck-local --valid-for 10m --output token | Set-Clipboard
```

**2. Start the app.** This command works in either terminal:

```text
dotnet run --project HabitCheck.Api --launch-profile http -- --Storage=Memory
```

**3. Open [My Habits](http://localhost:5199/)**, paste the token into **Short-lived demo token**, and select **Show my habits**. To switch participants, run the token command in a second terminal with `"Demo B"` instead of `"Demo A"`. Press **Ctrl+C** in the server terminal to stop the demo. In memory mode, restarting restores the sample data.

## Architecture

```mermaid
flowchart TD
    browser["My Habits (HTML and JavaScript)"]
    subgraph app["ASP.NET Core on .NET 10 (local or Docker)"]
        auth["JWT validation and HabitOwner policy"]
        api["HabitsController"]
        store{"IHabitStore"}
        memory["In-memory store"]
        ef["PostgresHabitStore via EF Core"]
    end
    browser -->|REST requests with bearer token| auth
    auth -->|Authenticated user| api
    api -->|Habits and check-ins by owner| store
    store -->|Memory| memory
    store -->|Postgres| ef
    ef -->|TLS| db[("PostgreSQL (hosted demo: Neon)")]
```

ASP.NET Core serves the browser page and the REST API. For each API request, the controller gets the owner ID from the validated token's `sub` claim, not from the request body. At startup, the `Storage` setting selects one of two implementations:

| Mode | Where records live | When to use it |
| --- | --- | --- |
| In memory (default) | Inside the running API; reset on restart | Presentations, experiments, and automated checks |
| PostgreSQL | In a database, accessed through Entity Framework Core | Keeping history across restarts or sharing the same database across laptops |

The API can also run in a **Linux Docker container**. Docker is optional; the [hosted database guide](./Hosted-Database.md) explains how to run the API against Neon. The [local database guide](./Local-Database.md) covers starting a separate PostgreSQL instance with Compose.

**Demo scope:** the locally issued tokens are for learning and demonstrations, not production user accounts. Keep the demo on localhost. Never upload tokens, signing keys, or database credentials.

## Verify it

On every push and pull request, [GitHub Actions](.github/workflows/ci.yml) builds the API and runs the integration and browser tests on Windows. To run the same checks locally:

- **API:** Run `dotnet test HabitCheck.Api.Tests` to check habit creation, duplicate check-ins, and separation between users.
- **Browser:** With Node.js 22+ and Microsoft Edge installed, run `npm --prefix HabitCheck.Browser.Tests ci` once, then `npm --prefix HabitCheck.Browser.Tests test`. The test adds a habit through the page, checks in twice, reloads, and switches users.

Both checks start their own in-memory API. Neither touches saved PostgreSQL records.

For the reasoning behind the demo, see the [business requirements](./Business-Requirements.md) and [user stories and acceptance criteria](./User-Stories.md).
