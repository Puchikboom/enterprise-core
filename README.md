# Enterprise Core — Procurement workflow

Independent full-stack vertical slice: Angular 18 / ASP.NET Core 8 / PostgreSQL 16. Demonstrates transaction boundaries, explicit workflow rules, optimistic version checks and reviewable audit events. Synthetic business data only.

```mermaid
flowchart LR
  UI[Angular workspace] --> API[ASP.NET Core API]
  API --> Rules[Workflow rules]
  API --> Store[Npgsql repository]
  Rules --> Store
  Store --> Tx[Atomic PostgreSQL transaction]
  Tx --> P[(Purchases)]
  Tx --> E[(Transition events)]
```

A request starts as draft → submitted → approved or rejected. Terminal states cannot transition. The repository locks the row, checks the caller's version, updates status and inserts an event in a single transaction. Competing decisions cannot both win. SQL is parameterized and the database adds constraints. The UI displays the history, derived metrics and status controls.

## Run locally

Requires PostgreSQL 16, .NET 8 SDK, Node 20/22 and npm. Create a disposable local database using your own credentials and apply the schema:

```bash
psql "$DATABASE_URL" -v ON_ERROR_STOP=1 -f db/001_init.sql
export ConnectionStrings__Postgres='Host=127.0.0.1;Database=enterprise;Username=YOUR_USER;Password=YOUR_LOCAL_PASSWORD'
dotnet run --project backend/EnterpriseCore.csproj
```

Separate terminal:

```bash
cd frontend
npm install
npm start
```

Open http://127.0.0.1:4200. The development proxy forwards the API to loopback port 5080.

## Verification

GitHub Actions provisions a disposable PostgreSQL instance, applies SQL, compiles the backend and runs HTTP integration checks including competing approval/rejection requests. A separate job compiles Angular. Local integration can run via `python tests/integration.py` while the API is running against a disposable DB. The test leaves one synthetic record in that database.

## Scope and next steps

This is not a deployed enterprise system. No authentication, RBAC, actor attribution, real procurement, pagination beyond the bounded 200-record list, or cloud deployment. Audit events describe status changes, not an immutable security audit log. Angular metrics summarize the loaded records only. The API binds to loopback; never expose it publicly. Add identity/authorization, connection-secret management, versioned dependency locking, migration automation, and browser accessibility checks before production consideration.
