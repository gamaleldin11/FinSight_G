# FinSight — Complete System Report

> Audience: FinSight engineering team. This is a full technical walk-through of the system as it exists in the `production-ready` branch — architecture, data model, every major flow, the API surface, integrations, the frontend, and how to run/host it. Diagrams are Mermaid (render on GitHub / most Markdown viewers).

---

## 1. What FinSight is

FinSight is an **AI-driven cash-flow forecasting and financial co-pilot ("Virtual CFO") SaaS** for small/medium companies. A company's transaction history is distilled into a daily time-series, fed to a forecasting model (Nixtla TimeGPT) to project 30/60/90-day cash balances, and an LLM agent (via LangFlow) writes a plain-English CFO explanation and raises alerts. Users can also run **what-if scenarios** (hiring, investment, one-off events) and chat with an **AI assistant**.

A distinctive design choice is the **simulated-time demo model**: each company has a `SimulatedToday` clock that can be advanced day-by-day so the product can be demoed against a fixed dataset without waiting for real time to pass.

### Roles
| Role | Who | Capabilities |
|------|-----|--------------|
| **Admin** | Platform operator (provisioned via support flow) | Manage all companies/users, view all support tickets, cross-tenant. No `CompanyId`. |
| **Owner** | Owns one company | Full company control: run forecasts, scenarios, advance time, manage cash threshold, manage accountants. |
| **Accountant** | Assigned to one Owner's company | Upload invoices/CSVs, read dashboard/forecasts, use AI assistant. **Cannot** run forecasts, run scenarios, advance time, or manage the team. |

---

## 2. Technology stack

**Backend** — `BackEnd/BackEnd/BackEnd.csproj`
- **.NET 10** / ASP.NET Core Web API (`net10.0`, nullable + implicit usings enabled)
- **EF Core 10** (`Microsoft.EntityFrameworkCore.SqlServer`) → **SQL Server**
- **ASP.NET Identity** (`IdentityDbContext<ApplicationUser>`) for users/roles
- **JWT Bearer auth** (`Microsoft.AspNetCore.Authentication.JwtBearer`)
- **SignalR** for real-time push
- **Hangfire** (`Hangfire.SqlServer`) for background jobs
- **AutoMapper 16**, **CsvHelper 33**, **Google.Apis.Auth 1.75** (Google sign-in), **Swashbuckle** (Swagger), **MediatR 14**, health checks (`AspNetCore.HealthChecks.SqlServer`/`.Uris`)

**Frontend** — `FrontEnd/package.json`
- **Angular 17.2** (hybrid: NgModule root + standalone components), **TypeScript 5.4**
- **RxJS 7.8**, **@microsoft/signalr 10**, **chart.js 4.5** (cash-flow charts)

**External services**
- **Nixtla TimeGPT** — time-series forecasting
- **LangFlow** (self-hosted / ITI gateway) — agentic orchestration (CFO analysis, scenario analysis, RAG chat)
- **Anthropic Claude / Groq** — LLM (chat assistant / categorization)
- **Google Identity** — social login
- **Gmail SMTP** — alert & notification emails

---

## 3. High-level architecture

```mermaid
flowchart TB
    subgraph Client["Frontend — Angular SPA (port 4200 / Vercel)"]
        UI[Components + Pages]
        SVC[Services + RxJS state]
        SR1[SignalR client]
    end

    subgraph API["Backend — ASP.NET Core (port 7124 / runasp.net)"]
        CTRL[Controllers]
        MW[Auth + Tenant filter + Exception handler]
        SRV[Domain services]
        HUB[SignalR FinSightHub]
        HF[Hangfire jobs]
        EF[(EF Core + Global Query Filters)]
    end

    DB[(SQL Server)]
    NIX[Nixtla TimeGPT]
    LF[LangFlow agents]
    LLM[Anthropic / Groq]
    SMTP[Gmail SMTP]
    GOOG[Google Identity]

    UI --> SVC --> CTRL
    SR1 <-->|WebSocket| HUB
    CTRL --> MW --> SRV --> EF --> DB
    HF --> SRV
    SRV -->|forecast| NIX
    SRV -->|trigger analysis| LF
    LF -->|webhook: data pull| CTRL
    LF -->|webhook: results| CTRL
    SRV -->|chat| LLM
    SRV -->|emails| SMTP
    CTRL -->|verify id token| GOOG
    HUB -->|push| SR1
```

**Key idea:** the LLM/forecasting work is **asynchronous**. A forecast row is saved immediately with a `"Pending..."` explanation; LangFlow later calls **back into the API** to pull context and then posts the finished analysis to a webhook, which updates the row and **pushes a SignalR event** so the UI refreshes live.

---

## 4. Repository layout

```
FinSight/
├── BackEnd/BackEnd/                 # ASP.NET Core project (BackEnd.csproj)
│   ├── Controllers/                 # 16 API controllers
│   ├── Services/                    # domain + integration services
│   ├── Repositories/                # generic repo + UnitOfWork + scenario services
│   ├── Models/                      # EF entities (+ Models/Scenarios, Models/ErrorModels)
│   ├── Context/                     # FinSightContext (DbContext) + design-time factory
│   ├── DTOs/                        # Commands (writes) + Queries (reads)
│   ├── Hubs/                        # FinSightHub (SignalR)
│   ├── Infrastructure/              # Forecasting (Nixtla), Security (WebhookSecret), HealthChecks
│   ├── Configurations/              # settings option classes + health-check extensions
│   ├── Profilers/                   # AutoMapper DomainProfile
│   ├── Migrations/                  # EF migrations
│   ├── Program.cs                   # composition root / pipeline
│   ├── appsettings.json             # config with BLANK secrets (see §5)
│   └── appsettings.example.json     # documents required secret keys
├── BackEnd/BackEnd.Tests/           # xUnit integration + unit tests
└── FrontEnd/                        # Angular SPA
    ├── src/app/components/          # reusable + admin components
    ├── src/app/Pages/               # routed pages (dashboard, scenarios, upload…)
    ├── src/app/services/            # HTTP + state + SignalR services
    ├── src/environments/            # apiUrl config
    ├── proxy.conf.json              # dev proxy → localhost:7124
    └── vercel.json                  # prod rewrites → runasp.net
```

---

## 5. Configuration & secrets model

**Secrets are externalized.** `appsettings.json` ships with **blank** secret values; real values are supplied per-environment:

| Environment | Source of secrets |
|-------------|-------------------|
| **Development** (local) | .NET **User Secrets** (`secrets.json`, keyed by `UserSecretsId` in the csproj) or environment variables |
| **Production** | Environment variables (double-underscore form, e.g. `JwtSettings__SecretKey`) or `appsettings.Production.json` (untracked) |

Config precedence (later wins): `appsettings.json` → `appsettings.{Environment}.json` → **User Secrets (Development only)** → environment variables.

**Required keys** (see `appsettings.example.json`): `ConnectionStrings:default`, `JwtSettings:SecretKey`, `LangFlow:ApiKey`, `LangFlow:WebhookSecret`, `ForecastingSettings:ApiKey` (Nixtla), `LLMSettings:ApiKey` (Groq/Anthropic), `EmailSettings:Password`. `Google:ClientId` is public and stays in `appsettings.json`.

> ⚠️ **User Secrets only load in the Development environment.** If the app runs as Production without env vars set, it will fail at startup with *"The ConnectionString property has not been initialized."* Ensure `ASPNETCORE_ENVIRONMENT=Development` locally.

### Running it locally
Two terminals:
```powershell
# 1) Backend  (from BackEnd/BackEnd — the folder with BackEnd.csproj)
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run            # → https://localhost:7124  (Swagger at /swagger)

# 2) Frontend (from FrontEnd)
npm install           # first time only
npm start             # ng serve --proxy-config proxy.conf.json → http://localhost:4200
```
Dev seed account (Development only): **`testuser@example.com` / `Test123!`** (Owner).

---

## 6. Data model

```mermaid
erDiagram
    Company ||--o{ ApplicationUser : "has members"
    Company ||--o{ Transaction : ""
    Company ||--o{ Forecast : ""
    Company ||--o{ Alert : ""
    Company ||--o{ InvoiceBill : ""
    Company ||--o{ ChatHistory : ""
    Company ||--o{ DailyAggregatedTransaction : ""
    Company ||--o{ Scenario : ""
    Forecast ||--o{ ForecastDataPoint : "history + predicted"
    ApplicationUser ||--o{ ChatHistory : "author"
    ApplicationUser ||--o{ SupportTicket : "submitter"
    Scenario ||--o{ ScenarioEvent : ""
    Scenario ||--o{ ScenarioForecast : ""
    Scenario ||--o{ ScenarioResult : ""
    ScenarioForecast ||--o{ ScenarioResult : ""
    ScenarioResult ||--o{ ScenarioAlert : ""
```

### Core entities
- **Company** — the tenant. Holds `CashBalance`, `CashThreshold` (alert floor), `SimulatedToday` (demo clock), soft-delete + audit columns. Owns transactions, forecasts, alerts, invoices, chats, users.
- **ApplicationUser** (extends `IdentityUser`) — `FullName` + nullable **`CompanyId`** (null = Admin or an accountant awaiting assignment). The `CompanyId` is the linchpin of multi-tenancy.
- **Transaction** — one ledger line: `Date`, `Type` (Revenue/Expense), `Amount`, `Category`, `VendorCustomer`, `CostBehavior` (Fixed/Variable), audit + soft delete.
- **DailyAggregatedTransaction** — per-company, per-day roll-up (`TotalRevenue`, `TotalExpense`, `NetCashFlow`). **This is what the forecast reads** — raw transactions are distilled into this table. Indexed on `(CompanyId, Date)`.
- **Forecast** + **ForecastDataPoint** — a forecast run stores headline KPIs (`Cash30/60/90Days`, `Revenue30Days`, `Expense30Days`, `RiskLevel`, `AIExplanation`) plus a series of data points (`IsPredicted` distinguishes history from projection — the chart draws both).
- **Alert** — `AlertType` (Anomaly/LowCash/TrendReversal), `Severity` (Info/Warning/Critical), `Message`, `SuggestedAction`, `IsRead`.
- **InvoiceBill** — AR/AP item: `Type` (Receivable/Payable), `Status` (Pending/Paid/Overdue), `DueDate`, `Amount`. Drives the "upcoming cash movements" ledger.
- **ChatHistory** — AI-assistant Q&A per `SessionId`, linked to company + author.
- **SupportTicket** — contact-form ticket; `RequestAdminPrivileges` is the path to Admin elevation; `Status` + `AdminResponse`.

### Scenario subsystem (`Models/Scenarios`)
- **Scenario** — a what-if (`ScenarioType` Hire/Investor/Event/Mixed, `Status` Draft→Simulated→Applied/Rejected, `HorizonDays`), tenant-scoped via nullable `CompanyId`.
- **ScenarioEvent** — a modeled change: one-time and/or recurring amounts with optional growth %, date range, `GroupKey` (for investor comparison sets).
- **ScenarioForecast** — the computed projection (`DailyBalancesJson`, optional `BaseForecastId`).
- **ScenarioResult** + **ScenarioAlert** — the AI explanation + any scenario-specific alerts.

> Cascade note: scenario children cascade-delete from `Scenario`/`ScenarioForecast`, but `ScenarioResult → Scenario` uses `NoAction` to avoid SQL Server multiple-cascade-path errors. See `FinSightContext.OnModelCreating`.

---

## 7. Multi-tenancy (the most important cross-cutting concern)

Tenant isolation is enforced **at the data layer** via **EF Core global query filters**, so no controller can accidentally leak another company's data.

```mermaid
flowchart LR
    JWT["JWT: CompanyId claim"] --> TS[TenantService]
    TS -->|CompanyId + EnforceTenant| CTX[FinSightContext]
    CTX -->|"HasQueryFilter: !EnforceTenant OR CompanyId == tenant.CompanyId"| Q[Every tenant query]
```

- **`TenantService`** (`Services/TenantService.cs`, scoped) reads the `CompanyId` claim from the current request's JWT via `IHttpContextAccessor`:
  - No authenticated user (background job / webhook / startup) → `EnforceTenant = false` (unfiltered).
  - Role **Admin** → `EnforceTenant = false` (manages all tenants).
  - Authenticated with a company → `EnforceTenant = true`, `CompanyId = <claim>`.
  - Authenticated **without** a company (accountant awaiting assignment) → `CompanyId = 0` sentinel → matches nothing (they see an empty state until assigned).
- **`FinSightContext`** applies `HasQueryFilter(e => !_tenant.EnforceTenant || e.CompanyId == _tenant.CompanyId)` to: **Transaction, Forecast, Alert, ChatHistory, InvoiceBill, DailyAggregatedTransaction, Scenario**.
- **Intentionally NOT filtered:** `Company` and `ApplicationUser` — Identity lookups, login, registration and Admin CRUD must cross companies.
- **Background/agent code** (e.g. `ForecastingJob`, `AggregationHelper`) runs with no HTTP user and additionally calls **`.IgnoreQueryFilters()`** while scoping explicitly by `CompanyId` — the "God mode" batch path.
- The `CompanyId` claim is injected in **`TokenService.GenerateToken`**, so both Owners and their accountants carry their company automatically.

### Role → endpoint authorization matrix
| Area | Admin | Owner | Accountant |
|------|:---:|:---:|:---:|
| Dashboard / `GET forecast/latest` / read invoices & transactions | ✓ (all) | ✓ | ✓ |
| Upload invoices / CSV transactions | – | ✓ | ✓ |
| AI assistant (`/api/chat`) | ✓ | ✓ | ✓ |
| `POST forecast/generate` | – | ✓ | ✗ |
| Scenarios (all) | – | ✓ | ✗ |
| Advance simulated time / dataset ingest/compress | – | ✓ | ✗ |
| Cash-threshold, Team management | – | ✓ | ✗ |
| Users / Companies / Admin dashboard / all tickets | ✓ | ✗ | ✗ |

Enforced by `[Authorize(Roles=…)]` **on top of** the tenant filter (defense in depth).

---

## 8. Authentication & authorization

Two token transports are supported simultaneously: an **`Authorization: Bearer` header** and an **HTTP-only `jwt` cookie**.

```mermaid
sequenceDiagram
    participant U as Browser (Angular)
    participant API as AccountController
    participant ID as Identity/UserManager
    participant TK as TokenService

    U->>API: POST /api/Account/Login (email, password)
    API->>ID: check credentials
    ID-->>API: user + roles
    API->>TK: GenerateToken(user, roles)
    TK-->>API: JWT (claims: NameId, Name, Role[], CompanyId)
    API-->>U: token in body + Set-Cookie: jwt (HttpOnly)
    Note over U: token also stored in localStorage
    U->>API: subsequent requests (Bearer header + cookie via withCredentials)
    API->>API: JWT validated → TenantService reads CompanyId claim
```

- **`TokenService`** signs an HS256 JWT (issuer/audience/expiry from `JwtSettings`, key from config — **no hardcoded fallback**, throws if missing). Claims: `NameIdentifier`, `Name`, `Jti`, one `Role` per role, and **`CompanyId`** (if present).
- **`Program.cs`** JWT setup also reads the token from the `jwt` cookie if the `Authorization` header is absent (`OnMessageReceived`), and requires HTTPS metadata outside Development.
- **Google login** (`google-login` / `google-register`) verifies the Google ID token via `Google.Apis.Auth` against `Google:ClientId`, then mints the same JWT.
- **Frontend** `auth.interceptor.ts` attaches `withCredentials: true` + the Bearer header from `localStorage`; on **401** it clears the token and redirects to `/login`. `auth.guard.ts` protects the `/app` shell; `getRole()` drives role-gated navigation.
- **Admin elevation** is only via the support-ticket flow (a user requests it; an Admin approves) or an existing Admin calling `POST /api/Account/admin` — you **cannot** self-register as Admin.

---

## 9. Core domain flows

### 9.1 Registration & template data seeding
```mermaid
flowchart TB
    R[POST /api/Account/Register role=Owner] --> C[Create Company defaults: cash 10k, threshold 3k]
    C --> T["Copy template Company 789's transactions<br/>with ±15% random variation"]
    T --> A["AggregationHelper.RebuildAggregatesForCompanyAsync<br/>→ DailyAggregatedTransaction rows"]
    A --> U[Create user + assign Owner role]
```
- **Template Company `789`** ("LangFlow Target Corp") is seeded by `DatabaseSeeder` at startup from a CSV dataset (~7,000+ transactions) and is also the fixed target used by the LangFlow agent tests.
- A new **Owner** gets a private copy of 789's transactions (each amount scaled by a random 0.85–1.15 factor, so every tenant's data is unique but realistic), then aggregates are rebuilt from those rows.
- **Accountants register company-less** and are linked later via the Team flow (§9.7).

### 9.2 Simulated-time model
Each `Company.SimulatedToday` is the "current date" for that tenant. `POST /api/dataset/advance-time` (Owner) moves it forward; forecasting and KPIs are computed relative to it. This lets the fixed dataset be replayed day-by-day in demos.

### 9.3 Forecasting pipeline (the flagship flow)
Triggered nightly by Hangfire (`nightly-forecasting-job`, `Cron.Daily`) or on demand by an Owner (`POST /api/forecast/generate`). Runs in `ForecastingJob.ExecuteAsync`.

```mermaid
sequenceDiagram
    participant JOB as ForecastingJob (Hangfire)
    participant DB as SQL Server
    participant NIX as Nixtla TimeGPT
    participant LF as LangFlow agent
    participant CTX as ContextController (webhook-secret)
    participant WH as AgentWebhookController (webhook-secret)
    participant HUB as SignalR
    participant MAIL as Gmail

    JOB->>DB: read DailyAggregatedTransaction (<= SimulatedToday), IgnoreQueryFilters
    JOB->>JOB: accumulate running cash balance (base 50k)
    JOB->>NIX: ForecastRequest (values, dates, horizon=90, freq=D)
    NIX-->>JOB: 90 predicted points
    JOB->>JOB: compute Cash30/60/90, revenue/expense 30d, RiskLevel
    JOB->>DB: save Forecast (AIExplanation = "Pending...") + DataPoints
    alt risk High/Medium
        JOB->>DB: add danger Alert
    end
    JOB->>LF: TriggerCfoAnalysisAsync(forecastId, company…)
    LF->>CTX: GET company summary / top expenses / latest forecast
    CTX-->>LF: financial context JSON
    LF->>WH: POST /cfo-alerts { forecastId, AIExplanation, alerts[] }
    WH->>DB: update AIExplanation + insert alerts
    WH->>HUB: ReceiveForecastUpdate + ReceiveAlertUpdate
    HUB-->>JOB: (UI reloads dashboard)
    WH->>MAIL: email every company member per alert
```

**Risk rule:** `High` if the lowest cash point in the next 30 days < `CashThreshold`; `Medium` if the lowest in 90 days < threshold; else `Low`.

**Why asynchronous:** the LLM call can be slow/rate-limited, so the forecast is persisted first and the explanation fills in later via the webhook + SignalR push. If LangFlow is unconfigured/fails, the forecast's `AIExplanation` is set to a friendly error message and the job records the failure.

### 9.4 AI CFO assistant (chat)
`POST /api/chat/ask` (`ChatController` → `ChatService`) — any authenticated member asks a question; the service uses the LLM (LangFlow RAG chat / Anthropic-Groq) and persists `ChatHistory` per `SessionId`. `GET /api/chat/history` returns the session transcript. On the frontend this is both a floating `chat-widget` and the full `assistant` page.

### 9.5 Scenario simulator
```mermaid
sequenceDiagram
    participant O as Owner (Angular)
    participant SC as ScenariosController
    participant GEN as ScenarioTransactionGenerator
    participant SF as ScenarioForecastService
    participant LF as Scenario LangFlow agent
    participant AT as ScenarioAgentToolsController (webhook-secret)

    O->>SC: POST /api/scenarios (+ events)
    O->>SC: POST /api/scenarios/{id}/simulate
    SC->>GEN: project events into future transactions
    SC->>SF: compute daily balances → ScenarioForecast (DailyBalancesJson)
    SC->>LF: trigger scenario analysis
    LF->>AT: GET scenario-context summary / forecast
    LF->>AT: POST /webhooks/langflow/scenario-results { AIExplanation, alerts[] }
    O->>SC: GET /api/scenarios/forecast/{id}/result  (frontend polls every 2s)
    SC-->>O: ScenarioResult + ScenarioAlerts
```
Owners can also **compare investor options** (`POST /api/scenarios/{id}/compare-investors`, grouped by `GroupKey`) and change status (`PATCH …/status`). *(Result delivery currently uses 2s polling on the frontend; a SignalR push is a noted future improvement.)*

### 9.6 Data ingestion (CSV → chart)
`POST /api/invoices/upload` and `POST /api/transactions/upload` (Owner **or** Accountant) parse CSV via CsvHelper (`InvoiceCsvParser` / `BankStatementCsvParser`), write `Transaction`/`InvoiceBill` rows stamped with the caller's `CompanyId`, and rebuild `DailyAggregatedTransaction` — so the dashboard chart reflects the new data. `TransactionCategorizer` classifies lines (Fixed/Variable, category).

### 9.7 Team / accountant management
`TeamController` (Owner-only, `CompanyId` always taken from the Owner's claims — never client-supplied):
- `POST /api/team/accountants` — **provision new**: create user + `Accountant` role + set `CompanyId` (temp password).
- `POST /api/team/accountants/invite` — **link existing**: find a company-less registered accountant by email, set their `CompanyId` (rejects if already assigned).
- `GET /api/team/accountants` — list the company's accountants.
- `DELETE /api/team/accountants/{id}` — unassign (null the `CompanyId`).

An accountant with no company sees an "awaiting assignment" screen instead of the dashboard.

### 9.8 Alerts & email
Alerts are created by the forecasting job (risk breaches) and by the LangFlow agent (anomalies). `AlertsController` lists/marks read/applies recommendations. When the agent posts alerts, `AgentWebhookController` emails **every member of the company** (Owner + assigned Accountants) via `EmailService` (Gmail SMTP). Admins (no `CompanyId`) are not emailed.

---

## 10. API reference (by controller)

| Controller | Base route | Auth | Key endpoints |
|-----------|-----------|------|---------------|
| **AccountController** | `api/Account` | mixed | `Login`, `Register`, `google-login`, `google-register`, `profile` (auth), `logout` (auth), `admin` (Admin), `company/cash-threshold` (Owner), `change-password` (auth) |
| **ForecastController** | `api/forecast` | auth | `GET latest`; `POST generate` (Owner); `POST chat` |
| **DatasetController** | `api/dataset` | auth | `GET transactions`; `POST ingest`/`compress`/`advance-time` (Owner) |
| **TransactionsController** | `api/transactions` | auth | `POST upload`, `GET`, `PUT {id}`, `DELETE {id}` |
| **InvoiceController** | `api/invoices` | auth | `POST upload`, `GET`, `POST {id}/mark-paid` |
| **AlertsController** | `api/alerts` | auth | `GET`, `GET unread`, `PUT {id}/read`, `POST {id}/apply-recommendation`, `POST {id}/send-email`, `POST seed` (Dev) |
| **ChatController** | `api/chat` | auth | `POST ask`, `GET history` |
| **ScenariosController** | `api/scenarios` | Owner | CRUD scenarios/events, `POST {id}/simulate`, `GET forecast/{id}/result`, `POST {id}/compare-investors`, `PATCH {id}/status` |
| **TeamController** | `api/team` | Owner | `GET/POST accountants`, `POST accountants/invite`, `DELETE accountants/{id}` |
| **SupportController** | `api/Support` | auth | `POST tickets`, `GET tickets/my`; `GET tickets` + `PUT tickets/{id}/respond` (Admin) |
| **AdminController** | `api/admin` | Admin | `GET dashboard` |
| **UsersController** | `api/users` | Admin | full CRUD |
| **CompaniesController** | `api/companies` | Admin | full CRUD |
| **AgentWebhookController** | `api/webhooks/langflow` | **WebhookSecret** | `POST cfo-alerts` |
| **ContextController** | `api/context` | **WebhookSecret** | company `summary`, `expenses/top`, `forecasts/latest` |
| **ScenarioAgentToolsController** | `api/scenario-context` | **WebhookSecret** | scenario `summary`, `forecast`, `POST webhooks/langflow/scenario-results` |

**`[WebhookSecret]`** (`Infrastructure/Security/WebhookSecretAttribute.cs`) is a shared-secret filter: the caller (LangFlow) must send `X-Webhook-Secret` matching `LangFlow:WebhookSecret` (constant-time compare). If the secret isn't configured, the endpoint returns **503** (secure by default). These endpoints are **not** JWT-protected because they're service-to-service.

---

## 11. Background jobs (Hangfire)

- Storage: SQL Server (same connection string). Dashboard at **`/hangfire`**, **Admin-only** outside Development (`HangfireAdminAuthorizationFilter`).
- Recurring job: **`nightly-forecasting-job`** → `ForecastingJob.ExecuteAsync(null)` daily (all companies).
- Hangfire is **disabled under the `Testing` environment** so integration tests boot without a database.

---

## 12. Real-time (SignalR)

- Hub: **`FinSightHub`** at **`/hubs/finsight`**, strongly-typed via `IFinSightClient`:
  - `ReceiveForecastUpdate(forecastId, companyId)`
  - `ReceiveAlertUpdate(companyId)`
- Server pushes from `AgentWebhookController` after the agent posts results.
- Frontend `signalr.service.ts` connects (with auto-reconnect), exposes `forecastUpdate$` / `alertUpdate$`; the dashboard subscribes and calls `state.loadAll()` to refresh live when a forecast/alert lands.

---

## 13. External integrations

| Service | Client | Purpose | Config |
|---------|--------|---------|--------|
| **Nixtla TimeGPT** | `Infrastructure/Forecasting/NixtlaTimeGptClient` (`IForecastingService`) | 90-day cash forecast | `ForecastingSettings:ApiKey/BaseUrl` |
| **LangFlow (CFO)** | `LangFlowOrchestratorClient` | async CFO analysis + alerts | `LangFlow:WebhookUrl/ApiKey/WebhookSecret` |
| **LangFlow (Scenario)** | `ScenarioLangFlowOrchestratorClient` | scenario analysis | `LangFlow:ScenarioWebhookUrl` |
| **LangFlow (RAG chat)** | via `ChatService` | assistant answers | `LangFlow:RagChatUrl` |
| **Anthropic / Groq** | `AnthropicClaudeService` (`ILLMService`) | LLM completions | `LLMSettings:*` |
| **Google Identity** | `GoogleAuthService` | verify ID token | `Google:ClientId` |
| **Gmail SMTP** | `EmailService` (`IEmailService`) | alert/notification email | `EmailSettings:*` |

All HTTP clients are registered via `IHttpClientFactory` (`AddHttpClient<…>`).

---

## 14. Frontend architecture

- **Hybrid Angular**: NgModule root (`app.module.ts`, `app-routing.module.ts` with `useHash: true`) hosting a mix of module-declared and **standalone** components (e.g. `team`, `admin-support`).
- **Routing**: public `login`/`register`/`google-register`; protected `/app` shell (`DashboardLayoutComponent` + `AuthGuard`) with children: `dashboard`, `alerts`, `scenarios(/new,/:id/results,/:id/compare)`, `dataset`, `upload`, `assistant`, `invoices`, `team`, `support`, `admin-support`, plus admin `admin-dashboard`/`companies`/`users`.
- **State**: `DashboardStateService` holds signals for profile/forecast/invoices and exposes `loadAll()`. Chart rendering is `cash-flow-chart` (chart.js). AI text is rendered by `cfo-explanation`.
- **Services** (`src/app/services`): one per API area (`auth`, `forecast`, `dataset`, `scenario`, `alert`, `chat`, `company`, `user`, `admin`, `support`, `team`) + cross-cutting `signalr`, `notification`, `theme`, `token`. All read the API base from **`environment.apiUrl`** (`/api`, proxied/rewritten to the backend).
- **Role-gated nav** (`sidebar.ts`): distinct `ownerMenu` / `accountantMenu` / `adminMenu` chosen by `authService.getRole()`. Admin "Support Tickets" → `/app/admin-support` (manage), users' "Support" → `/app/support` (submit).

---

## 15. Deployment & hosting

```mermaid
flowchart LR
    B[Browser] --> V["Vercel-hosted SPA"]
    V -->|"/api/* and /hubs/* rewrite (vercel.json)"| API["Backend @ finsight-ai.runasp.net"]
    API --> DB[(Hosted SQL Server @ databaseasp.net)]
```
- **Frontend** deploys to **Vercel**. `FrontEnd/vercel.json` rewrites `/api/*` and `/hubs/*` to `https://finsight-ai.runasp.net` (server-side), so the browser stays same-origin → **no CORS needed** in that setup. `/(.*)` falls back to `index.html` (SPA).
- **Local dev** uses `proxy.conf.json` → `https://localhost:7124` (so `ng serve` hits your local backend). Both rely on `environment.apiUrl = '/api'`.
- **Backend** is hosted at **runasp.net** against a hosted SQL Server (`databaseasp.net`).
- **CORS** (for any cross-origin case): allowlist from `Cors:AllowedOrigins` (default `http://localhost:4200`), `AllowCredentials()`.

---

## 16. Cross-cutting concerns

- **Global exception handling** — `GlobalExceptionHandler` + `AddProblemDetails()`: exceptions are logged server-side and returned as generic `ProblemDetails` (no leaking `ex.Message`).
- **HTTPS** — `UseHttpsRedirection()`; JWT requires HTTPS metadata outside Development.
- **Swagger** — Development only.
- **Health checks** — `GET /api/health` (SQL Server + external URIs via `IHttpClientFactory`).
- **Startup** — `Program.Main` (async) migrates the DB, seeds roles, seeds the dev test user (Development only), and seeds template data; all startup DB work + Hangfire are skipped under the `Testing` environment.
- **Testing** — `BackEnd.Tests` uses `CustomWebApplicationFactory` (`Testing` environment, in-memory config, mocked forecasting/LangFlow clients) so tests are hermetic (no real DB/secrets).

---

## 17. Operational notes & gotchas

1. **Blank secrets by design.** A blank connection string / JWT key stops the app booting outside tests — set User Secrets (Dev) or env vars (Prod). See §5.
2. **User Secrets are Development-only.** Wrong `ASPNETCORE_ENVIRONMENT` → secrets ignored → "ConnectionString not initialized."
3. **The backend never "finishes."** It's a long-running server; heavy first-run output is EF logging migrations + seeding. Set `Microsoft.EntityFrameworkCore` to `Warning` to quiet it.
4. **Migrations run on startup** (`db.Database.Migrate()`) — pointing at a **shared** DB will apply pending migrations (e.g. `AddCompanyIdToDailyAggregatedAndScenario`, which adds nullable `CompanyId` columns + backfills legacy rows to company `789`). Additive and backward-compatible, but it does alter the shared schema.
5. **Template company `789`** is special — the seed target and the LangFlow agent's fixed test company. Don't delete it.
6. **Sign convention:** aggregates store expenses as negative (`TotalExpense = -Σexpense`), consistent across `AggregationHelper` and `ForecastingJob`.
7. **Two LangFlow clients** (CFO vs scenario) are intentional, pointing at different flows.
8. **Scenario results** are delivered by 2s frontend polling today; a SignalR push is the planned upgrade.

---

*Generated from a code-level review of the `production-ready` branch. For the required secret-rotation checklist see `SECURITY_ACTIONS.md`; for the multi-tenancy rationale see `Data Privacy & Multi-Tenancy Architecture.md`.*
