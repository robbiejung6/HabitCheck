# HabitCheck: user stories and acceptance criteria

These scenarios define how to demonstrate the [business requirements](./Business-Requirements.md). The names and dates are fictional and fixed so the checks work on any machine, regardless of today's date.

**Starting example:** Demo A owns "Read for 20 minutes," with one check-in on 2026-01-05. Demo B is a separate fictional participant used only in the authentication milestone. Start each scenario from its stated conditions rather than relying on an earlier scenario's changes.

| Story | Given | When | Then |
| --- | --- | --- | --- |
| **Create a habit (BR-01).** As a participant, I want to choose what I practice. | Demo A has only the sample reading habit. | A creates "Walk after lunch" and lists their habits. | Both habits appear, each with a distinct ID. The walk has no check-ins. |
| **Correct a mistake (BR-01).** I want to know when my entry is invalid. | A has one habit. | A submits a name containing only spaces. | The API reports that a name is required and the list still contains one habit. |
| **Record a day (BR-02, BR-03).** I want to log a completion and see it later. | A has the starting reading history and a walk with no check-ins. | A checks in for reading on 2026-01-07 and views both histories. | Reading shows January 5 and 7, with no entry for January 6. The walk history remains empty. |
| **Avoid double counting (BR-02).** I want a repeated submission to leave my history accurate. | Reading already has a check-in on 2026-01-05. | A submits that habit and date again. | The API reports that the check-in already exists. The history still has exactly one entry for that date. |
| **Keep history private (BR-04; authentication milestone).** I want my progress visible only to me. | A owns the reading habit; B has a separate identity. | B lists habits, requests A's reading history by ID, and tries to add a check-in to it. An unauthenticated caller also requests the history. | B's list excludes A's habit. Neither caller receives A's history, and A's records remain unchanged. |
| **Try a clean demo (BR-05; in-memory milestone).** As a learner, I want a fresh start without cleanup. | A has added a walk during a demo run. | The learner stops and restarts the API. | The sample reading habit and January 5 check-in return; the walk does not. |
| **Resume locally (BR-05; database milestone).** I want to restart without losing my test work. | The test database was initialized and A added a walk. | The learner restarts the API against that same database. | The walk remains, and there is still only one sample reading habit and one January 5 check-in for it. |
| **Reproduce elsewhere (BR-05).** As a learner, I want to demonstrate the project without sharing my records. | The first machine has an extra check-in. A second machine has the prerequisites, source, and sample definitions but no database or tokens from the first. | The learner follows the setup instructions on the second machine, using an empty database if applicable. | The reading habit starts with only the January 5 check-in. No paid account, Git operation, or access to the first machine is required. |

**Suggested first demonstration:** run the create-habit and invalid-name scenarios in memory. They establish one useful API behavior and its failure case before database setup is needed.

## One-command API demo check

From the project folder, with the .NET 10 SDK or a compatible later SDK and the .NET 10 ASP.NET Core runtime installed, run:

```powershell
dotnet test .\HabitCheck.Api.Tests
```

The tests build the API and start it in memory with temporary demo identities. Demo A creates **Walk after lunch** and submits the same date twice. The second submission must return `409 Conflict`, and history must contain exactly one entry. Demo B must not see the habit in the list or retrieve the habit or its history by ID. The test host and records are discarded when the run finishes. No browser, Docker container, Neon credentials, or running API are needed.

## One-command browser demo check

With the same .NET prerequisites, Microsoft Edge and Node.js 22+ installed, run `npm.cmd --prefix .\HabitCheck.Browser.Tests ci` once from the project folder. Then run:

```powershell
npm.cmd --prefix .\HabitCheck.Browser.Tests test
```

Playwright starts a separate in-memory API on `127.0.0.1:15299` (leave that port free) and runs Edge headlessly. It creates a habit through the page, clicks **Check in today** twice, reloads to verify one saved local date, and switches to Demo B to verify the habit is no longer visible. The test closes Edge and its API when finished; it does not use Docker, Neon, or your demo tokens.
