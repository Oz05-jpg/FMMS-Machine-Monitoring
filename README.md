# FMMS Machine Monitoring

[ฉบับย่อภาษาไทย (Thai summary)](README.th.md)

A machine-monitoring and maintenance web app for a generic factory: machine registry, simulated sensor data, threshold alerts, preventive maintenance, work orders, and a dashboard. Built with ASP.NET Core MVC, EF Core and SQL Server.

This is a self-directed portfolio project, not a commissioned or deployed system. Its scope is modeled on the needs described in real manufacturing-plant IT Developer job postings in Thailand, used as a realistic scope to build against. It has no affiliation with any company and was never assigned or delivered to one.

**All sensor data is simulated.** A background service generates readings; there is no PLC, Node-RED or real IoT hardware connected.

## At a glance

| | |
|---|---|
| What it is | Machine registry, simulated sensor data, threshold alerts, preventive-maintenance work orders and a dashboard, for a small sample plant (3 machines, 9 channels) |
| Stack | C# · ASP.NET Core MVC (.NET 10) · EF Core · SQL Server · Razor + Bootstrap 5 |
| Data | All simulated. No PLC or real hardware |
| Not built yet | Automated tests, deployment (see [Feature status](#feature-status)) |
| Where to start | [Feature status](#feature-status) → [Known limitations](#known-limitations) → [How to run](#how-to-run) |

Related repositories (specification and a learning base) are listed under [Related repositories](#related-repositories).

## Why this exists

Unplanned machine downtime is expensive, and many plants still track repairs on paper and spreadsheets: history is scattered, shift handoffs lose context, and nobody can say which machines break most often. This project turns that into one system: detect a problem, track it to resolution, and see the pattern over time instead of just the one ticket in front of you.

The simulator knows a small sample plant of three machines (codes `CP-001`, `EX-002`, `BM-001`) with three sensor channels each. See [`docs/architecture.md`](docs/architecture.md) for the illustrative process and data-flow diagrams.

## Feature status

Labels: **Implemented** (works in the code today) · **Simplified** (works, deliberately reduced) · **Deferred** (not planned for Release 1) · **Planned (#ticket)** (scheduled).

| Feature | Status | Notes |
|---|---|---|
| Machine registry (CRUD) | Implemented | Code, name, model, location, install date, status (`Running`/`Down`/`UnderMaintenance`). Unique machine code. |
| Sensor simulation | Implemented, disabled by default | Simulated readings every 5 s for 3 machines × 3 channels. Not real data. Set `SensorSimulation:Enabled` to `true` to run it. |
| Threshold alerts | Implemented | Warning/Critical thresholds are illustrative constants in code (Simplified). Alert raised after 3 breaching samples, cleared after 5 normal ones. |
| Alert → work order | Implemented | Critical alerts create an Urgent work order. Warning alerts create one only if the warning lasts 3 readings in a row. No new work order while the same machine and channel already has an open one. |
| Work orders (create / edit / delete) | Simplified | Open or closed only (closed = `ClosedDate` set), urgency `Low`/`Medium`/`High`/`Urgent`, type `Corrective`/`Preventive`. No status workflow, no root cause or parts-used fields. |
| Technician assignment | Simplified | A `TechnicianId` field on the work order. No technician management page. |
| Preventive maintenance | Simplified | Hourly background job creates a PM work order when a schedule is due within 7 days; closing it advances the schedule. Schedules are managed directly in the database (no UI). |
| Dashboard | Implemented | Machine status cards, open work orders by urgency, MTTR per machine with chart, and a card listing open alerts. |
| MTTR | Simplified | See the known limitation below. |
| Login + 4 roles (Operator / Technician / Supervisor / Manager) | Implemented | Cookie login. Operator: create work orders (read-only elsewhere). Technician: view all work orders, edit only assigned ones. Supervisor: only role that can assign technicians, delete work orders, and manage machines. Manager: read-only across the system. |
| Alerts page | Implemented | List and detail pages, read-only. Acknowledge is Deferred. |
| MTBF + top machines by breakdown | Planned (#008), 24 Jan 2027 | Not implemented. |
| xUnit tests | Planned (#009), 21 Feb 2027 | There are no automated tests yet. |
| Deployment + demo | Planned (#010), 21 Mar 2027 | |
| IoT ingestion endpoint (`X-Api-Key`) | Planned (#011), 31 Mar 2027 | |
| JWT, SignalR, LINE/SMTP notifications, PDF/Excel export, configurable threshold rules (`ThresholdRule` entity), Serilog, time-series DB | Deferred to Release 2 | Present in the design spec, not in this app. |
| Real PLC / Node-RED integration | Deferred to Release 2 | |

### Known limitations

- **MTTR is currently measured as work-order created → closed.** That includes time spent waiting for a technician, so it is closer to work-order lead time than true repair time. The dashboard footnote says so. Correct MTTR needs a work-order start timestamp, which does not exist yet.
- **Alert → work order rules have no automated tests yet.** The rules were fixed in #007. In one manual run of about 30 minutes, one Warning alert lasted long enough to create a work order and no duplicates appeared. No Critical alert occurred in that run, so the Urgent path and the duplicate guard still need tests (#009).
- **A machine with history cannot be deleted.** The app blocks deletion for a machine that has work orders, alerts, sensor readings or maintenance schedules. Work orders can be deleted in the UI (Supervisor), but sensor readings, alerts, and maintenance schedules have no screen to delete them, so in practice a machine with history cannot be deleted through the UI. There is no "retired" status (soft delete) yet to hide a decommissioned machine while keeping its history.
- **Timestamps mix local time and UTC** across work orders, and the close date is typed by the user. This affects MTTR accuracy.
- **Sensor readings are never purged**, so the table grows while the simulator runs.

## Tech stack

| Layer | Technology |
|---|---|
| Backend | C# on ASP.NET Core MVC (.NET 10) |
| ORM | Entity Framework Core (Code First, migrations) |
| Database | SQL Server |
| Frontend | Razor Views + Bootstrap 5, Chart.js (loaded from CDN) |
| Background work | Two hosted services (`BackgroundService` + `PeriodicTimer`): sensor simulation, preventive maintenance |
| Auth | ASP.NET Core Identity (cookie login, 4 roles) |
| Source control | GitHub |

No SPA framework and no microservices: a single MVC app that one developer can own end to end.

## How to run

Prerequisites: .NET 10 SDK, a SQL Server instance, and the `dotnet-ef` tool.

1. Edit `ConnectionStrings:DefaultConnection` in `FMMSMachineMonitoring/FMMSMachineMonitoring/appsettings.json`. The committed value points at the author's local SQL Server instance, so replace the server name with your own, for example `(localdb)\mssqllocaldb` or `.\SQLEXPRESS`.
2. From `FMMSMachineMonitoring/FMMSMachineMonitoring/`, create the database: `dotnet ef database update`
3. Start the app: `dotnet run`
4. On startup the app seeds demo data automatically: 4 demo accounts, 3 machines, 3 technicians and 2 preventive-maintenance schedules. Running the app again does not create duplicate rows.

Demo accounts (demo only, never reuse these credentials anywhere else):

| Username | Role | Password |
|---|---|---|
| OP001 | Operator | Password123! |
| TECH001 | Technician | Password123! |
| SUP001 | Supervisor | Password123! |
| MGR001 | Manager | Password123! |

The sensor simulation is disabled by default, so no alerts or work orders are generated on their own (set `SensorSimulation:Enabled` to `true` in `appsettings.json` to turn it on). The preventive-maintenance job runs once an hour and creates a work order for a schedule that is due within 7 days; its first run is one hour after startup.

## How I used AI
I used Claude Code to scaffold code structures, clarify unfamiliar concepts, and review diffs before committing.

- Code I typed myself: logic in controllers, models, and views—such as role-based authorization checks in `WorkOrdersController` and conditional edit buttons based on user roles.
- AI-scaffolded and customized by me: the card-based layout on the Index views for Work Orders and Machines.
- AI-written at my request: the page layout (Razor markup) of the Alerts pages and the Dashboard. The controllers, alert rules and the value logic in those views are code I typed myself.
- Documentation: the initial draft of the README was generated by AI (a one-time exception to typing everything myself), which I subsequently reviewed and edited.
- Bugs and logic issues I caught and fixed myself:
  - Swapped `Technician` and `Supervisor` roles in the edit button visibility logic.
  - Missing null check for `TechnicianId`.
  - Confusion between `[Bind]` attributes (fields accepted from form submissions) and manually mapping properties onto `existingWorkOrder` (values actually persisted to the database).

## Related repositories

FMMS is one system idea across three separate repositories. They are separate codebases, not one project.

| Repo | What it is |
|---|---|
| [FMMS-System-Design](https://github.com/Oz05-jpg/FMMS-System-Design) | The specification: SRS, system analysis and design (IEEE-style). Its target architecture goes beyond what has been built. |
| [FMMS-Core](https://github.com/Oz05-jpg/FMMS-Core) | A full-feature base built ticket by ticket while learning: Identity/Roles, JWT + refresh tokens, SignalR, Web API + Swagger, Excel/PDF export, xUnit + Moq, Docker, CI. |
| **FMMS-Machine-Monitoring (this repo)** | Re-designed from that SRS with a deliberately smaller scope: machine monitoring, sensor simulation, alerts, preventive maintenance, work orders, dashboard. This is the main portfolio piece. |

"Release 1" and "Release 2" in this README refer to releases of this repo only.

## Methodology

Built against the classic 6-phase SDLC (Planning & Requirement Analysis → Requirements → Design → Build → Testing → Deployment & Maintenance) as a documentation overlay on top of a ticket-based workflow. Phase map and artifacts: [`docs/sdlc-plan.md`](docs/sdlc-plan.md).

## Roadmap

- [x] **[Planning]** Domain research, business context, process flowcharts
- [x] **[Requirements]** Scope defined — [docs/requirements.md](docs/requirements.md)
- [x] **[Design]** ER diagram — [docs/er-diagram.md](docs/er-diagram.md) (Machine, Technician, WorkOrder, SensorReading, Alert, MaintenanceSchedule)
- [x] **[Build]** Machine registry CRUD
- [x] **[Build]** Work orders (simplified: open/closed) and technician field
- [x] **[Build]** Preventive maintenance generator (no management UI)
- [x] **[Build]** Sensor simulation, threshold alerts, alert → work order
- [x] **[Build]** Dashboard: status cards, open work orders by urgency, MTTR table + chart
- [x] **[Build]** #006 Login + 4 roles — 6 Dec 2026
- [x] **[Build]** #007 Alerts page (list and detail) + alert rule fixes — 18 Dec 2026
- [ ] **[Build]** #008 MTBF + top machines by breakdown — 24 Jan 2027
- [ ] **[Testing]** #009 xUnit tests — 21 Feb 2027
- [ ] **[Deployment]** #010 Deployment + demo — 21 Mar 2027
- [ ] **[Build]** #011 IoT ingestion endpoint (`X-Api-Key`) — 31 Mar 2027

## Documentation

[Requirements](docs/requirements.md) · [ER diagram](docs/er-diagram.md) · [Architecture and flow diagrams](docs/architecture.md) · [SDLC plan](docs/sdlc-plan.md)

<!-- TODO: add screenshots (dashboard: status cards, open work orders by urgency, MTTR chart; work order list) -->
<!-- TODO: add an architecture diagram and an alert / work order flow diagram as committed images or Mermaid -->

