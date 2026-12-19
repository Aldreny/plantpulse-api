# PlantPulse

Industrial device telemetry API and live dashboard, built with ASP.NET Core 8.

Devices push readings with their own API key. A background worker watches the readings against threshold
rules, opens alerts when a condition holds for a whole window, and closes them when it clears. Operators
sign in to manage devices, rules and alerts, and the dashboard served by the API shows the plant in real time.

![Dashboard](docs/screenshots/dashboard.png)

## What it does

- **Device registry** - register a device, receive its API key once, rotate or deactivate it. Only a SHA-256
  hash of the key is stored, plus an eight character prefix so keys can be told apart in the UI.
- **Ingestion** - one reading or a batch of up to 500, authenticated by the device key. Every reading carries
  a `clientReadingId`, so a device that retries after a timeout does not create a second row.
- **Threshold rules** - a rule targets one device or every device of a type, compares a metric against a
  threshold, and only counts when the condition holds for the whole window (30 seconds to 24 hours).
- **Alerts** - open, acknowledged, resolved, each transition written to an event log so the history survives.
- **Live dashboard** - static page served by the API, SignalR hub pushes new readings and alert changes.
- **Retention** - hourly rollups keep the readings table bounded: complete hours older than the retention
  window are aggregated and the raw rows deleted.

## Architecture

```
src/
  PlantPulse.Domain          entities, value rules, domain exceptions. No dependencies.
  PlantPulse.Application     use cases: auth, devices, ingest, rules, evaluation, alerts, retention, dashboard.
  PlantPulse.Infrastructure  EF Core, repositories, JWT and key hashing, background workers, seeding.
  PlantPulse.Api             controllers, device key authentication, SignalR hub, static dashboard, Swagger.
tests/
  PlantPulse.Tests           domain and application unit tests, plus API integration tests.
```

Dependencies point inward: `Api -> Infrastructure -> Application -> Domain`. The application layer talks to
interfaces (`IDeviceRepository`, `IUnitOfWork`, `IDateTimeProvider`, `ITelemetryNotifier`), so the tests run
the real services against a private SQLite database and a fake clock.

## Endpoints

| Method | Route | Auth | Purpose |
| --- | --- | --- | --- |
| POST | `/api/auth/login` | anonymous | Operator sign-in, returns an access and a refresh token |
| POST | `/api/auth/refresh` | anonymous | Rotates the refresh token, returns a new pair |
| POST | `/api/auth/revoke` | anonymous | Revokes one refresh token |
| GET | `/api/auth/me` | operator | The signed-in operator with their roles |
| GET | `/api/devices` | admin | Every device with its prefix and last contact |
| GET | `/api/devices/{id}` | admin | One device |
| POST | `/api/devices` | admin | Registers a device and returns its key once |
| PUT | `/api/devices/{id}` | admin | Renames or re-types a device |
| POST | `/api/devices/{id}/rotate-key` | admin | Issues a new key, invalidating the old one |
| POST | `/api/devices/{id}/deactivate` | admin | Stops a device from ingesting |
| POST | `/api/devices/{id}/activate` | admin | Re-enables a device |
| GET | `/api/devices/{id}/readings` | admin | Recent raw readings for a device |
| POST | `/api/ingest` | device key | One reading, idempotent on `clientReadingId` |
| POST | `/api/ingest/batch` | device key | Up to 500 readings, per-item rejects reported |
| GET | `/api/rules` | admin | Threshold rules |
| GET | `/api/rules/{id}` | admin | One rule with its target and window |
| POST | `/api/rules` | admin | Creates a rule |
| PUT | `/api/rules/{id}` | admin | Updates a rule |
| DELETE | `/api/rules/{id}` | admin | Deletes a rule |
| GET | `/api/alerts` | operator | Alert history, filtered by status or device |
| GET | `/api/alerts/{id}` | operator | One alert with its full event history |
| POST | `/api/alerts/{id}/acknowledge` | operator | Claims an open alert |
| POST | `/api/alerts/{id}/resolve` | operator | Closes an alert with a note |
| GET | `/api/dashboard/summary` | anonymous (read-only) | Devices, latest values, open alert count |
| GET | `/api/dashboard/devices/{id}/series` | anonymous (read-only) | Chart series, downsampled to 180 points |
| GET | `/health` | anonymous | Liveness probe |

`GET /swagger` documents all of it, including both security schemes.

![Swagger](docs/screenshots/swagger.png)

## Run it

With Docker Compose (SQL Server 2022 + the API):

```bash
docker compose up --build
# dashboard: http://localhost:8080  |  swagger: http://localhost:8080/swagger
```

Locally with the .NET 8 SDK, using SQLite and the built-in telemetry simulator:

```bash
dotnet run --project src/PlantPulse.Api
```

The first start seeds an operator account (`admin@plantpulse.dev` / `Admin12345`), four demo devices with
their keys printed in the log, and three threshold rules. The simulator pushes a reading every three seconds
and runs the kiln hot enough to trip its rule, so an alert appears on the dashboard within a minute.

Configuration is environment driven: `Database__Provider` (`Sqlite` or `SqlServer`),
`ConnectionStrings__DefaultConnection`, `Jwt__Key` (at least 32 characters), `Simulator__Enabled`,
`Retention__RawRetentionDays`.

## How the moving parts fit

**Device authentication.** Devices send `X-Device-Key`. A dedicated authentication handler hashes the header
and looks the hash up, so the plain key exists only in the response that created it. A separate authorization
policy keeps the two schemes apart: an operator JWT cannot ingest, and a device key cannot reach admin routes.

**Idempotent ingestion.** `(DeviceId, ClientReadingId)` is unique. A retry hits the constraint, is counted as a
duplicate and is not written again. A batch validates each reading and reports rejects per item instead of
failing the whole request.

**Threshold rules out of the request path.** Ingestion only writes. `RuleEvaluationWorker` runs every 30
seconds, loads the enabled rules, and for each device and rule asks whether the samples in the window all
satisfy the condition. The window counts only when the oldest sample is at the start of the window, so a rule
does not fire on a gap in the data. One open alert per device and rule; when the latest sample clears the
threshold, the alert resolves itself with actor `system`.

**Storage that stays fast.** Indexes follow the queries: `(DeviceId, RecordedAt)` for the series and the
evaluation window, unique `(DeviceId, ClientReadingId)` for idempotency, `(DeviceId, RuleId, Status)` for the
"is there already an open alert" check, and unique `(DeviceId, BucketStart)` for rollups. `Reading` uses a
`long` identity key because it is the table that grows.

**Retention.** `RetentionWorker` runs hourly, rolls complete hour buckets older than the window into
`ReadingAggregates` and deletes the raw rows, bucket first and delete second, so a crash in between is safe to
retry. The dashboard falls back to aggregates when raw rows have already been rolled up.

**One error contract.** Domain exceptions (`NotFound`, `Conflict`, `Forbidden`, `Unauthorized`, `Domain`) are
mapped by one middleware to RFC 7807 problem responses. Validation failures return `ValidationProblemDetails`
with per-field errors from a single action filter.

## Tests

```bash
dotnet test
```

79 tests, no external services:

- domain rules for devices, readings, threshold windows and the alert lifecycle
- application services against a private SQLite database with a fixed clock: ingestion, idempotency, rule
  evaluation (including the auto-resolve), retention and rollups, dashboard series and downsampling
- API integration tests through `WebApplicationFactory`: login, device key authentication, both ingest
  endpoints, the validation shape, the dashboard endpoints, Swagger and the static page

CI runs restore, build and the full test suite on every push.

## Licence

MIT - see [LICENSE](LICENSE).
