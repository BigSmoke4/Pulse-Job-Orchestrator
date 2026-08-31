# Pulse — Distributed Job Processing & Workflow Platform

Pulse is a distributed background job processing and workflow management
system: submit jobs, route them into priority queues, execute them on a
fleet of workers, retry failures with exponential backoff, schedule
recurring work, and watch the whole thing operate from an industrial,
skeuomorphic control-console dashboard.

> **Honesty note on this build.** This repository was generated in an
> environment with no .NET SDK, Docker, or network access available to
> compile or run it. Every file here was written with production-quality
> intent, but it has **not been build-verified**. Run `dotnet build`
> immediately after cloning and treat any compiler errors as expected
> first-pass friction on a project this size, not a broken foundation.
> The architecture, data flow, and module boundaries are real and
> intentional; some deeper edge cases (full RabbitMQ error-channel
> handling, exhaustive validation, a complete Identity UI) are
> implemented at "solid MVP" depth rather than "battle-tested at scale."

---

## 1. Why Pulse exists

Most take-home "job queue" demos fake the queue in memory and call it a
day. Pulse is built to demonstrate the opposite: a real modular-monolith
ASP.NET Core application that talks to real RabbitMQ and real Redis, with
retries, idempotency, distributed locking, and dead-lettering all wired
through actual infrastructure — while still being a single deployable
unit a recruiter can run with `docker compose up`.

## 2. Architecture: Modular Monolith

```
Modules/
  JobManagement/     Domain, Application, Infrastructure, Presentation
  QueueManagement/    "
  WorkerManagement/   "
  Scheduling/         "
  Monitoring/         "
  Identity/           "
Shared/
  Kernel/            Entity base class, Result<T>, IPulseModule contract
  Infrastructure/    RabbitMQ + Redis clients shared across modules
  Data/              The one PulseDbContext + DbSeeder
```

One process, one database, one deployable — but each module only talks to
another module through its `Application` interface (`IJobService`,
`IQueueService`, `IWorkerService`, ...). No module reaches into another
module's EF Core entities or repository directly. `Program.cs` discovers
every module through a shared `IPulseModule.RegisterServices(...)`
contract instead of hard-wiring each module's DI by hand.

## 3. Technology stack

| Concern | Choice |
|---|---|
| Web framework | ASP.NET Core MVC + Razor Views, .NET 9 |
| Database | SQL Server (Docker) / SQLite (local dev) via EF Core |
| Job broker | RabbitMQ (real client, durable queues, priority, DLX) |
| Distributed state | Redis (locks, idempotency keys, heartbeat cache) |
| Frontend | Centralized CSS/JS, no SPA framework |
| Auth | ASP.NET Core Identity, cookie auth, role-based authorization |
| Testing | xUnit (unit + SQLite-backed integration tests) |
| Docs/API | Swagger/OpenAPI in Development |
| Containerization | Docker + Docker Compose |

## 4. Database design

Core entities: `Job`, `JobAttempt`, `Queue`, `Worker`, `WorkerHeartbeat`,
`ScheduledJob`, `AuditLogEntry`, `SystemSetting`, plus ASP.NET Identity's
`User`/`Role` tables. Indexes are placed on the columns the UI and worker
actually query by: `Job.Status`, `Job.QueueName`, `Job.IdempotencyKey`, a
composite `(QueueName, Priority, Status)` index for worker dispatch
ordering, `ScheduledJob.NextRunAtUtc` for the scheduler's polling query,
and a unique index on `Queue.Name` / `Worker.Name`.

## 5. RabbitMQ architecture

Each logical Pulse queue (`DEFAULT`, `HIGH_PRIORITY`, `LOW_PRIORITY`,
`REPORTS`) maps to a durable RabbitMQ queue named `pulse.queue.<name>`
with `x-max-priority` set so `JobPriority` actually affects dispatch
order at the broker level, and `x-dead-letter-exchange` pointing at a
fanout exchange (`pulse.dlx`) bound to a matching `pulse.deadletter.<name>`
queue. Messages are published with `Persistent = true`; consumers use
manual ack (`autoAck: false`) and `BasicQos(prefetch: 1)` so one slow job
never starves the rest of a worker's queue.

## 6. Redis usage

- **Distributed locking** (`IDistributedLockService`) — a `SET NX PX` +
  token-checked Lua `DEL` on release, guarding `job:{id}` so two worker
  instances can never process the same job concurrently.
- **Idempotency** (`IIdempotencyService`) — `SET NX` keyed on the
  caller-supplied idempotency key; a duplicate submission with the same
  key returns the original job instead of creating a new one.
- **Worker heartbeat cache** (`IWorkerHeartbeatCache`) — short-TTL liveness
  pings, so the dashboard doesn't need to hit SQL Server every few seconds
  to answer "is this worker still alive."

## 7. Job lifecycle

```
Pending -> Queued -> Processing -> Completed
                         |
                         v
                      Failed -> Retrying -> Processing (loop)
                         |
                         v
                   DeadLettered  (attempts exhausted)

Pending/Queued/Processing/Retrying -> Cancelled (user action)
```

`Job` (in `Modules/JobManagement/Domain/Job.cs`) owns these transitions
itself — `MarkProcessing`, `MarkCompleted`, `MarkFailed`, `MarkCancelled`
— so "what transitions are legal" lives in one aggregate, not scattered
across controllers or the worker.

## 8. Retry strategy

Exponential backoff, unit-tested in isolation
(`Tests/UnitTests/RetryPolicyTests.cs`):

| Attempt | Delay |
|---|---|
| 1 | 5s |
| 2 | 15s |
| 3 | 45s |
| 4 | 2m 15s |

Configurable via `RetryPolicy.GetDelay(attempt, baseDelay)`.

## 9. Idempotency strategy

A job can carry an optional `IdempotencyKey`. `JobService.SubmitAsync`
checks SQL first for an existing job with that key (protects the
"already submitted" case); the worker additionally checks Redis before
executing (protects the "already executed, message redelivered" case).
Both checks are needed because they guard different failure windows.

## 10. Distributed locking

Every job execution acquires a Redis lock scoped to `job:{id}` before
running. If the lock can't be acquired (another worker already holds
it), the message is `nack`'d with `requeue: true` rather than executed
twice.

## 11. Worker architecture

`JobConsumerHostedService` (one instance per simulated worker, count set
by `Pulse:SimulatedWorkerCount`) connects to RabbitMQ, consumes from every
known queue, resolves an `IJobHandler` by job type, executes it, and
reports the result back through `PulseDbContext` and `IWorkerService`.
Workers send a heartbeat every 5 seconds; `SchedulerHostedService` sweeps
for workers that haven't heartbeat in 30+ seconds and marks them
`Offline`.

## 12. Job handler architecture

No giant switch statement — every job type is an `IJobHandler`:

```
IJobHandler
  ├── SendEmailJobHandler
  ├── GenerateInvoiceJobHandler
  ├── ProcessOrderJobHandler
  ├── DatabaseBackupJobHandler
  └── ReportGenerationJobHandler
```

Adding a new job type means adding a new handler class and registering
it in `JobManagementModule.RegisterServices` — nothing else changes.

## 13. Scheduling

`ScheduledJob` supports Once / Daily / Weekly / Monthly / Cron (via the
`Cronos` library). `IScheduleCalculator` is a pure function
(`ComputeNextRun`) kept deliberately separate from persistence so it's
unit-testable without a database — see `ScheduleCalculatorTests.cs`.

## 14. Skeuomorphic UI

All visual design lives in `wwwroot/css/*.css` — Razor views contain
markup and model binding only, no inline `<style>` blocks. The component
library (`skeuomorphic.css`) defines `.panel`, `.metal-panel`,
`.inset-panel`, `.physical-button`, `.toggle-switch`, `.status-led`,
`.digital-display`, `.gauge`, `.industrial-table`, `.warning/error/success-panel`,
and `.screw`/`.rivet` decorations — raised/pressed button states, inset
CRT-style digital displays, glowing status LEDs, and radial SVG gauges
drawn client-side in `wwwroot/js/components.js`.

## 15. Running locally

### Option A — Docker Compose (recommended, matches production topology)

```bash
docker compose up --build
```

Open **http://localhost:8080**. Sign in with the seeded account:

```
admin@pulse.local / ChangeMe123!
```

RabbitMQ's management UI is at `http://localhost:15672` (pulse /
pulse_password).

### Option B — Local .NET, SQLite, no Docker for the app itself

You'll still need RabbitMQ and Redis reachable somehow (e.g. run just
those two services via Docker):

```bash
docker run -d --name pulse-rabbit -p 5672:5672 rabbitmq:3.13-management
docker run -d --name pulse-redis -p 6379:6379 redis:7-alpine

dotnet restore
dotnet ef database update --project Pulse.csproj   # or let Program.cs auto-migrate on startup
dotnet run --project Pulse.csproj
```

By default (`appsettings.Development.json`) this targets SQLite
(`pulse.db` in the working directory), so no SQL Server container is
required for local development.

## 16. Testing

```bash
dotnet test
```

- `Tests/UnitTests` — pure logic: retry backoff math, job state-machine
  transitions, cron/date scheduling calculations.
- `Tests/IntegrationTests` — `JobService` exercised against a real
  (in-memory) SQLite database to verify idempotency and status
  transitions end-to-end, with RabbitMQ publishing swapped for a no-op
  fake so the suite doesn't require a running broker. True broker/Redis
  integration tests are intended to run in CI against the
  `docker-compose` stack.

## 17. Failure simulation

`/Monitoring/Simulation` exposes buttons to inject synthetic incidents
(database failure, Redis failure, slow worker, queue overload, job
failure, worker crash) so the system is demonstrable without needing to
manually break infrastructure — each trigger is recorded to the audit
log.

## 18. Security

- ASP.NET Core Identity with role-based authorization
  (`Administrator` / `Operator` / `Viewer`), cookie auth, account
  lockout after repeated failed logins.
- Anti-forgery tokens on every state-changing form.
- No secrets committed — connection strings, RabbitMQ credentials, and
  Redis config are read from `appsettings.json` / environment variables
  / `docker-compose.yml`, intended to be overridden via user-secrets or
  environment variables in real deployments.
- Centralized exception handling (`UseExceptionHandler`) so stack traces
  never reach the browser in non-Development environments.

## 19. Roles

| Role | Can do |
|---|---|
| Administrator | Everything — manage workers, queues, users, config, retry/delete jobs |
| Operator | Manage jobs, inspect workers, manage queues |
| Viewer | Read-only monitoring |

## 20. Future improvements

- Real end-to-end RabbitMQ/Redis integration tests running against the
  Compose stack in CI (currently only unit + SQLite-backed integration
  tests are included).
- A proper user-management UI for Identity (currently seeded, not
  self-service).
- Horizontal worker scaling as genuinely separate deployable containers
  instead of in-process `BackgroundService` instances.
- Cursor-based pagination on the jobs list instead of offset paging for
  very large job tables.
- A real time-series store (e.g. Prometheus) behind the monitoring
  charts instead of computing P95/avg from the last 200 completed jobs
  on read.

## License

Pulse is open-source software licensed under the MIT License.

Copyright © 2026 Ahanaf Mokammel.
