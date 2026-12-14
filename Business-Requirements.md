# HabitCheck: business requirements

These requirements describe the [HabitCheck demo](./README.md), not a production service.

## Purpose and audience

A person practicing a daily habit wants to answer two questions: "Did I do it on this date?" and "On which days did I do it?" The in-memory demo answers both without requiring a subscription or a cloud account.

The project owner is also the learner building the API. A second audience is someone trying the project on another computer: they should be able to explore a realistic example without receiving the owner's personal history or credentials.

## Scope and outcomes

| ID | Business requirement | Successful outcome |
| --- | --- | --- |
| BR-01 | A participant can create a named daily habit and find it again. | The new habit appears in their list. A blank name is rejected without creating a habit. |
| BR-02 | A participant can record completion for a habit on a calendar date. | The habit has at most one check-in for that date. Checking in for one habit does not mark another complete. |
| BR-03 | A participant can review a habit's progress. | They can see the recorded dates and distinguish a day with a check-in from one without. No check-in means "not recorded," not necessarily "failed." |
| BR-04 | Authenticated participants can access only their own habits and check-ins. | A second test identity cannot read or change the first identity's history, even if it knows a habit ID. |
| BR-05 | A learner can reproduce the demo on a second machine at no software or hosting cost, without Git. | With the documented prerequisites and a copy of the source, the learner can start with the same fictional records; no database copy, secrets, remote repository, or paid service is needed. |

## Data and portability

- **In memory.** Start each run with the same fictional example. Changes made through the API last only until the process stops. Use test data only.
- **PostgreSQL.** A database retains changes across restarts. An empty database can be initialized with the same example; ordinary restarts must not reset progress or duplicate sample records.
- **Portable means reproducible, not synchronized.** Copy the source, setup instructions, and sample definitions, not a live database or credentials. A check-in made on one machine should not appear on another just because they use the same sample.

## Delivery boundaries

The browser UI uses an ASP.NET Core REST API with separate JWT demo identities. The API can run locally or in Docker. PostgreSQL persistence is optional and uses EF Core. The API and browser tests run in memory without a hosted database.

A native mobile app, reminders, streak scoring, account registration, and public API hosting are outside the demo's scope.

See [User stories and acceptance criteria](./User-Stories.md) for examples and test commands.
