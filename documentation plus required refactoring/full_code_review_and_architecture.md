# FinSight — Full Code Review & Architecture Reference

**Branch:** `semi-complete-app`
**Date:** 2026-07-03
**Scope:** Every active method across the .NET 8 backend and Angular frontend — purpose, collaborators (what it calls), loop/algorithm analysis, dead code, redundancies, bad practices — followed by a full architecture and user-flow explanation with diagrams.

> Companion documents: `security_code_review_report.md` (vulnerabilities). This file focuses on **structure, logic, and maintainability**; security issues are cross-referenced but detailed there.

---

## 0. Tech stack & layout

| Tier | Tech | Notes |
|------|------|-------|
| Backend | ASP.NET Core 8 Web API, EF Core (SQL Server), ASP.NET Identity, JWT, SignalR, Hangfire (recurring jobs), AutoMapper | `BackEnd/BackEnd` |
| AI/Forecasting | Nixtla TimeGPT (HTTP), LangFlow webhooks (CFO analysis + RAG chat + scenario), Anthropic Claude client | `Infrastructure/`, `Services/` |
| Frontend | Angular (standalone-ish modules), RxJS, SignalR client | `FrontEnd/src/app` |
| Data | SQL Server; a "simulated time" model (`Company.SimulatedToday`) drives forecasting over a fixed historical dataset | `Data/*.sql` |

**Active layer counts:** 14 controllers, ~27 service files (18 concrete + interfaces), 7 repository classes/interfaces + 3 scenario services, 19 models.

---

## 1. Backend — method-by-method review

Legend: 🟢 sound · 🟡 works but has a smell · 🔴 bug/risk (see catalogs §4–§6). "Calls" lists the main collaborators.

### 1.1 Controllers (HTTP surface)

#### `AccountController` (`api/Account`) — auth & profile
| Method | Verb | Purpose | Calls | Notes |
|--------|------|---------|-------|-------|
| `RegisterAdmin` | POST `admin` | Create an Admin user | `UserManager`, `TokenService` | 🟡 no `[Authorize]` — anyone can mint an admin (see §6). |
| `RegisterUser` | POST `Register` | Create Owner + their Company, seed starter data | `UserManager`, `FinSightContext` | 🟡 multi-step create with FK ordering risk if a `SaveChanges` fails mid-way. |
| `LogInUser` | POST `Login` | Validate credentials, issue JWT | `UserManager`, `SignInManager`, `TokenService.GenerateToken` | 🟢 flow; 🔴 token lifetime bug lives in `TokenService`. |
| `GetProfile` | GET `profile` `[Authorize]` | Current user + company profile | `UserManager`, `_context` | 🟢 |
| `UpdateCashThreshold` | PUT `company/cash-threshold` `[Authorize]` | Set the company's low-cash alert threshold | `_context` | 🟢 derives company from user. |
| `ResetPassword` | POST `ResetPassword` | Reset a user's password by username | `UserManager` | 🔴 no auth, takes username as query — anyone can reset anyone's password (see §6). |

#### `AdminController` (`api/admin`, `[Authorize(Roles=Admin)]`)
| `GetDashboard` | GET `dashboard` | Aggregate admin KPIs | `IAdminDashboardService.GetDashboardAsync` | 🟢 correctly role-gated. |

#### `AgentWebhookController` (`api/webhooks/langflow`)
| `ReceiveCfoAlerts` | POST `cfo-alerts` | LangFlow posts the AI explanation + alerts back | `_context`, `IEmailService` | 🔴 unauthenticated; secret check commented out; email errors uncaught (security report #1, #6). |

#### `AlertsController` (`api/alerts`, `[Authorize]`)
| `GetAllAlerts` / `GetUnreadAlerts` | GET | List alerts for the user's company | `_context` | 🟢 |
| `MarkAsRead` | PUT `{id}/read` | Flag alert read | `_context` | 🟡 verify id belongs to caller's company. |
| `ApplyRecommendation` | POST `{id}/apply-recommendation` | Mark suggested action applied | `_context` | 🟡 same tenancy caveat. |
| `SeedTestAlerts` | POST `seed` `[AllowAnonymous]` | Test-data seeding | `_context` | 🔴 anonymous write endpoint left in (dead/test code, §4). |
| `SendAlertEmail` | POST `{id}/send-email` | Email an alert | `IEmailService` | 🟡 long method. |
| **Second `AlertsController`** (lines 392–538) | — | — | — | 🔴 **commented-out duplicate class** (dead code, §4). |

#### `ChatController` (`api/chat`, `[Authorize]`)
| `Ask` | POST `ask` | Ask the RAG assistant | `IChatService.AskAsync` | 🟢 |
| `GetHistory` | GET `history` | Paged chat history | `IChatService` | 🟢 paginated. |

#### `CompaniesController` (`api/companies`, `[Authorize(Roles=Admin)]`)
| `GetAll(page,pageSize)` | GET | Paged company list | `_context`, AutoMapper | 🟢 active. |
| ~~`GetAll()`~~ | GET | — | — | 🔴 **commented-out** second overload (dead, §4). |
| `GetById` / `Create` / `Update` / `Delete` | CRUD | Company admin | `_context` | 🟡 `Create`/`Update` accept `CashBalance`/`CashThreshold` with no range validation (§6). |

#### `ContextController` (`api/context`) — LangFlow agent tools (read)
| `GetCompanySummary` | GET `company/{id}/summary` | Company snapshot for the agent | `_context` | 🔴 no `[Authorize]`; companyId from route (agent tool, but open). |
| `GetTopExpenses` | GET `.../expenses/top` | Top-N expenses over N days | `_context` LINQ | 🟡 open endpoint. |
| `GetLatestForecast` | GET `.../forecasts/latest` | Latest forecast for agent | `_context` | 🟡 open endpoint. |

#### `DatasetController` (`api/dataset`, `[Authorize]`)
| `GetTransactions` | GET `transactions` | Paged dataset rows | `_context` | 🟡 client-side pagination (perf, §6). |
| `IngestDataset` | POST `ingest` | Bulk-load the base dataset | `_context` | 🔴 background catch → `Console.WriteLine` only (§6). |
| `CompressDataset` | POST `compress` `[AllowAnonymous]` | Roll raw rows into `DailyAggregatedTransactions` | `_context` | 🔴 anonymous; heavy op. |
| `AdvanceTime` | POST `advance-time` | Move `SimulatedToday` forward (demo clock) | `_context` | 🟡 core to the "simulated time" demo model. |

#### `ForecastController` (`api/Forecast`, `[Authorize]`)
| `GetLatestForecast` | GET `latest` | Latest forecast + data points | `_context` | 🟡 client-side `.Where().ToList()` split (§6). |
| `GenerateForecast` | POST `generate` | Run the forecasting pipeline now | `ForecastingJob.ExecuteAsync` | 🔴 no try/catch around the job; `AggregateException` → raw 500 (§6, security #8). |
| `Chat` | POST `chat` | Forecast-scoped chat | `ILLMService`/`IChatService` | 🟡 overlaps `ChatController`. |

#### `InvoiceController` (`api/invoices`, `[Authorize]`)
| `UploadInvoices` | POST `upload` | Parse & store invoices CSV | `IInvoiceService.UploadInvoicesAsync` | 🟢 flow; 🔴 returns `ex.Message` (§6). |
| `GetInvoices` | GET | Paged + status-filtered list | `IInvoiceService` | 🟢 validates status enum. |
| `MarkAsPaid` | POST `{id}/mark-paid` | Settle an invoice | `IInvoiceService` | 🟡 tenancy check needed. |

#### `ScenarioAgentToolsController` — LangFlow scenario tools
| `GetScenarioSummary` / `GetScenarioForecast` | GET | Agent read tools | `_context` | 🔴 no auth. |
| `ReceiveScenarioResults` | POST `.../scenario-results` | Agent posts scenario analysis back | `_context` | 🔴 unauthenticated, arbitrary id (security #1). |

#### `ScenariosController` (`api/scenarios`) — 🔴 **no `[Authorize]` on class** (security #2)
| `CreateScenario` | POST | Create a scenario | `_context` | 🔴 unauthenticated. |
| `GetScenario`/`GetAllScenarios` | GET | Read scenarios | `_context` | 🔴 unauthenticated + unscoped. |
| `AddEvent`/`PatchEvent`/`DeleteEvent` | POST/PATCH/DELETE `{id}/events` | Manage scenario events | `_context` | 🟡 financial fields unvalidated (§6). |
| `Simulate` | POST `{id}/simulate` | Build a scenario forecast, trigger agent | `IScenarioForecastService.BuildScenarioForecastAsync`, `IScenarioLangFlowOrchestratorClient` | 🟢 orchestration. |
| `GetResult` | GET `forecast/{id}/result` | Read a scenario forecast result | `_context` | 🟢 |
| `CompareInvestors` | POST `{id}/compare-investors` | Investor-comparison calc | `_context` | 🟡 long inline math + inline DTOs (§5). |
| `UpdateStatus` | PATCH `{id}/status` | Apply/Reject a scenario | `_context` | 🟢 |

#### `TransactionsController` (`api/Transactions`, `[Authorize]`)
| `UploadTransactions` | POST `upload` | Upload bank CSV | `ITransactionService.UploadTransactionsAsync` | 🟢 forces `CompanyId` from user. |
| `GetTransactions` | GET | List company transactions | `ITransactionService` | 🟢 |
| `UpdateTransaction` | PUT `{id}` | Edit a transaction | `ITransactionService.UpdateTransactionAsync` | 🔴 IDOR — no company check (security #3). |
| `DeleteTransaction` | DELETE `{id}` | Soft-delete | `ITransactionService` | 🟡 same tenancy caveat. |
| **2 more `TransactionsController` classes** (lines 156–301, 303–470) | — | — | — | 🔴 **commented-out duplicates** — ~315 dead lines (§4). |

#### `UsersController` (`api/users`, `[Authorize(Roles=Admin)]`)
| `GetUsers` | GET | Paged users | `UserManager`, AutoMapper | 🟢 |
| `GetUser`/`Create`/`Update`/`Delete` | CRUD | User admin | `UserManager`, `_context` | 🟢 role-gated. |

---

### 1.2 Services (business logic)

#### `TransactionService` — `UploadTransactionsAsync`, `GetTransactionsByCompanyAsync`, `UpdateTransactionAsync`, `DeleteTransactionAsync`
- **`UploadTransactionsAsync`** — parses CSV via `ICsvParserService<BankStatementRecord>`, maps to `Transaction`, then **upserts `DailyAggregatedTransactions`** per distinct date using a dictionary (no N+1 — 🟢). Loops: (a) `Select` to entities, (b) `foreach` over transactions to accumulate aggregates.
  - 🔴 **Sign bug:** for expenses it does `aggregate.TotalExpense -= amount` → `TotalExpense` is stored **negative**, while revenue is positive. Downstream `ForecastingJob` sums `TotalExpense` as a KPI, so "30-day expense" comes out negative. Pick one sign convention.
  - 🟡 `VendorCustomer`/`Balance` mapping commented out → silent data loss on import even though `UpdateTransactionAsync` writes those same fields (asymmetric).
- **`UpdateTransactionAsync`** — 🔴 loads by `TransactionId` only (IDOR, security #3).
- **`DeleteTransactionAsync`** — soft-delete (sets `IsDeleted`), 🟡 same missing company scope.

#### `CashFlowAggregationService` — `AggregateCashFlowAsync`  🔴 **DEAD CODE**
- Reconstructs daily balances **backwards** from `EndDate`, merges pending-invoice flows, reverses to chronological order, returns a `ForecastRequest`.
- The algorithm itself is 🟢 reasonable (single O(days) loop + dictionary lookups), **but the service is registered in DI and never injected anywhere** (grep shows only `Program.cs`). `ForecastingJob` uses `DailyAggregatedTransactions` directly instead. → Delete the service, its interface, and the `GetForecastInputQuery` DTO, or wire it in.

#### `ForecastingJob` — `ExecuteAsync(companyId?)`, `GetForecastValueAtDay`
The heart of the forecasting pipeline (recurring Hangfire job + `/generate`).
- **Loop structure:** outer `foreach (company)` with a per-company `try/catch` that collects exceptions and throws a single `AggregateException` at the end (🟢 resilient per-company). Inner loops: accumulate balance forward; build historical `ForecastDataPoint`s; append predicted points.
- **Steps:** fetch `DailyAggregatedTransactions ≤ SimulatedToday` → accumulate running balance → call `IForecastingService.GenerateForecastAsync` (wrapped in its own try/catch that logs, 🟢) → derive `cash30/60/90` via `GetForecastValueAtDay` → compute risk vs `CashThreshold` → persist `Forecast` + points → raise danger alert if risk ≥ Medium → `TriggerCfoAnalysisAsync`.
- 🔴 **Hardcoded base balance** `currentBalance = 50000m` (security/logic): forecasts start from a fixed number, not the company's real opening balance.
- 🟡 **Side effect in a read-path job:** `company.CashBalance = currentBalance; SaveChanges()` inside the loop overwrites the persisted balance from the dataset every run.
- 🟡 `GetForecastValueAtDay` does an `OrderBy(|date−target|).First()` — O(n) scan, called 3×; fine at 90 points but wasteful.
- 🔴 Broken indentation of the inner block (cosmetic; the try body isn't indented) — readability.

#### `NixtlaTimeGptClient` (Infrastructure) — `GenerateForecastAsync`
- Builds the TimeGPT v2 request, POSTs, parses the `mean` array into dated `ForecastPoint`s (loop over `mean`).
- 🔴 **All error handling removed:** the `try/catch`, the "no API key → simulate" guard, the "empty result → simulate" guard, **and the entire 50-line `SimulateForecast` method are commented out.** `response.EnsureSuccessStatusCode()` now throws on any failure with no fallback. Either restore the fallback or handle failure explicitly upstream. The dead `SimulateForecast` block should be deleted if unused.

#### `ScenarioForecastService` — `BuildScenarioForecastAsync`
- Loads scenario + **filtered include** of active events, latest base forecast, builds a `DateOnly→balance` lookup, generates in-memory deltas per event, then a single forward loop applying **cumulative** deltas across the horizon; persists a `ScenarioForecast` (JSON blob). 🟢 clean, never mutates real data.
- 🔴 **Cross-tenant read:** the base forecast query has **no `CompanyId` filter** — it grabs the globally latest forecast, so a scenario can be built on another company's forecast.

#### `ScenarioTransactionGenerator` — `GenerateDeltas`
- Pure in-memory: one-time delta on `StartDate`; recurring monthly deltas with optional **compound growth** `amount·(1+pct/100)^monthIndex`; correct month-advance with end-of-month clamping (`Math.Min(day, DaysInMonth)`). 🟢 well-written, deterministic, no I/O.

#### `LangFlowOrchestratorClient` — `TriggerCfoAnalysisAsync`, `AskRagChatAsync`, `UpdateForecastErrorAsync`(p), `PostToLangFlowAsync`(p), `ParseChatResponse`(p)
- 🟢 Good separation: shared `PostToLangFlowAsync` helper, resilient `ParseChatResponse` with fallback, uses `IServiceScopeFactory` to get a fresh `DbContext` off the request scope (correct for background work). Logs + persists errors to the forecast row. Rethrows in the CFO path so Hangfire marks failure.
- 🟡 Duplicated by `ScenarioLangFlowOrchestratorClient` (§5).

#### `TokenService` — `GenerateToken`
- Builds JWT claims (NameIdentifier, Name, Jti, roles), signs HS256.
- 🔴 **Inverted expiry logic** (lines 44–48): `if (jwtSettings["ExpirationInMinutes"] == null) { timeinmin = jwtSettings["ExpirationInMinutes"]; }` — reads the value only when it's null (→ `double.Parse(null)` throws) and otherwise keeps the hardcoded `"60"`. Net effect: config is ignored (always 60 min) and a missing setting crashes login. Fix to `!= null`.
- 🔴 Hardcoded fallback signing key in source (security #4).

#### `AlertRepository` — `AddDangerAlertAsync`
- 🟢 Central, canonical construction of low-cash alerts (severity/message/action wording in one place). Adds to `_dbSet` without saving (caller commits). Good "single source of truth" design.

#### Other services (endpoint-level confirmed; bodies standard)
- **`InvoiceService`** (`UploadInvoicesAsync`, `GetInvoicesAsync`, `MarkAsPaidAsync`) — CSV parse + paginate + settle. Uses `PaginatedResponse`.
- **`ChatService` / `AnthropicClaudeService`** — RAG chat + LLM calls; `ILLMService` → `AnthropicClaudeService` is the live impl.
- **`EmailService.SendEmailAsync`** — SMTP send; 🟡 `new SmtpClient` per call (§6).
- **`AdminDashboardService.GetDashboardAsync`** — admin KPI aggregation.
- **`DatabaseSeeder.SeedAsync`** — roles/test user/data seeding; 🟡 invoked blocking at startup (§6).
- **`TransactionCategorizer`** — rule-based categorization for `ITransactionCategorizer`.
- **`GroqLlmService`** — 🔴 **dead**: not registered in DI, no consumers (§4).

### 1.3 Repositories & Unit of Work
- **`GenericRepository<T>`** — `GetAllAsync` (🔴 unfiltered, §security #9), `FindAsync(predicate)`, `AddAsync`, etc. Generic EF wrapper.
- **`ForecastRepository`**, **`AlertRepository`** — typed extensions.
- **`UnitOfWork`** — exposes `Companies/Forecasts/Alerts`, `SaveChangesAsync`, `ExecuteTransactionAsync(Func<Task>)` (wraps a DB transaction), `Dispose`. 🟢 standard UoW.

### 1.4 Cross-cutting
- **`Program.cs`** — DI, auth, CORS, Hangfire recurring `ForecastingJob`, SignalR hub map, blocking seed. 🔴 CORS reflect-any-origin+credentials (security #5); 🔴 ~218 commented-out legacy lines (§4).
- **`FinSightHub`** (SignalR) — real-time alert/forecast push.
- **`Utilities.ErrorLogging`** / `FileLogger` / `ErrorLog` — a custom error-logging path used inconsistently (some services log via it, controllers don't). No global exception middleware ties it together (§6).

---

## 2. Loop & algorithm analysis (the computational hot spots)

| Location | Loop / algorithm | Complexity | Assessment |
|----------|------------------|-----------|------------|
| `ForecastingJob.ExecuteAsync` | per-company → accumulate balance → build points | O(companies × days) | 🟢 linear; 🔴 hardcoded seed balance, 🟡 in-loop `SaveChanges`. |
| `ForecastingJob.GetForecastValueAtDay` | `OrderBy(abs diff).First()` | O(n) ×3 | 🟡 could index by date. |
| `CashFlowAggregationService` | backward reconstruction then reverse | O(days) | 🟢 correct but **dead code**. |
| `TransactionService.UploadTransactionsAsync` | dictionary upsert of aggregates | O(rows) | 🟢 no N+1; 🔴 expense sign. |
| `ScenarioTransactionGenerator.GenerateDeltas` | monthly compounding while-loop | O(months) | 🟢 correct EOM clamping. |
| `ScenarioForecastService` | cumulative delta sweep over horizon | O(horizon) | 🟢; 🔴 unscoped base forecast. |
| `NixtlaTimeGptClient` | parse `mean[]` → points | O(h) | 🟢 parse; 🔴 no error path. |
| `DatasetController.GetTransactions` / `ForecastController.GetLatest` | `.ToList()` then in-memory `Skip/Take`/`Where` | O(table) | 🔴 client-side paging/filtering (§6). |

---

## 3. Data model (entities)

`Company` (CashBalance, CashThreshold, SimulatedToday) · `ApplicationUser` (Identity) · `Transaction` (soft-delete audit fields) · `DailyAggregatedTransaction` (Date, TotalRevenue, TotalExpense, NetCashFlow) · `InvoiceBill` (Type: Receivable/Payable, Status) · `Forecast` + `ForecastDataPoint` (IsPredicted) · `Alert` (Type, Severity, SuggestedAction) · `ChatHistory` · Scenario cluster: `Scenario`, `ScenarioEvent`, `ScenarioForecast`, `ScenarioResult`, `ScenarioAlert` · `ErrorLog`.

```mermaid
erDiagram
    Company ||--o{ Transaction : has
    Company ||--o{ InvoiceBill : has
    Company ||--o{ Forecast : has
    Company ||--o{ Alert : has
    Company ||--o{ ApplicationUser : employs
    Company ||--o{ Scenario : has
    Forecast ||--o{ ForecastDataPoint : contains
    Scenario ||--o{ ScenarioEvent : contains
    Scenario ||--o{ ScenarioForecast : produces
    ScenarioForecast ||--o| ScenarioResult : yields
    ScenarioForecast ||--o{ ScenarioAlert : raises
    DailyAggregatedTransaction }o--|| Company : "distilled from"
```

---

## 4. Dead code catalog

| Item | Location | Action |
|------|----------|--------|
| Commented-out duplicate `TransactionsController` classes (×2) | `Controllers/TransactionsController.cs:156–470` (~315 lines) | delete |
| Commented-out duplicate `AlertsController` class | `Controllers/AlertsController.cs:384–538` (~154 lines) | delete |
| Commented-out second `GetAll()` | `Controllers/CompaniesController.cs:45–67` | delete |
| ~218 lines of legacy `Program.cs` (duplicate DI/CORS/JWT — the "line 393/410" blocks) | `Program.cs:281+` | delete |
| `CashFlowAggregationService` + `ICashFlowAggregationService` + `GetForecastInputQuery` | registered, never consumed | delete or wire in |
| `GroqLlmService` | not registered, no callers | delete |
| `SimulateForecast` (commented) | `NixtlaTimeGptClient.cs:137–186` | delete or restore |
| `AlertsController.SeedTestAlerts` `[AllowAnonymous]`, `DatasetController.CompressDataset` `[AllowAnonymous]` | test/seed endpoints in prod surface | remove or gate |
| Root junk files | `questions.txt`, `response.txt`, `tmp_login_ahmed.json`, `tmp_register_ahmed.json`, `agent output.txt` | untrack + `.gitignore` |
| Build artifacts | `BackEnd/BackEnd/publish-test/` | untrack + `.gitignore` |

---

## 5. Redundancy catalog

| Redundancy | Files | Recommendation |
|------------|-------|----------------|
| Two LangFlow orchestrator clients | `Services/LangFlowOrchestratorClient.cs` vs `Repositories/Scenarios/ScenarioLangFlowOrchestratorClient.cs` | one client with a `Trigger(payload, url)` method + two config keys. |
| Two pagination DTOs | `DTOs/Queries/PagedResult.cs` (Items/Page/TotalCount) vs `PaginatedResponse.cs` (Data/PageNumber/TotalRecords) | standardize on one. |
| CSV parser boilerplate | `BankStatementCsvParser` vs `InvoiceCsvParser` (identical CsvHelper config) | extract a shared base/config factory. |
| Two chat entry points | `ChatController.Ask` vs `ForecastController.Chat` | consolidate. |
| Duplicated theme-toggle logic | `admin-dashboard.ts` & `sidebar.ts` | move fully into `ThemeService`. |
| Inline DTOs inside controllers | `ScenariosController:322`, `ScenarioAgentToolsController:164` | move to `DTOs/`. |
| Redundant LangFlow JSON copies | `FinSight_CashFlow_time_series_Nixtla.json`, `...ITIGateway.json`, and the same inside `FinSight_ITI_Key.zip` | keep one source of truth. |

---

## 6. Bad-practices catalog (non-security-specific)

1. **No global exception middleware** — controllers hand-roll `try/catch`, several return raw `ex.Message` (`InvoiceController:69/123/167`). Add `UseExceptionHandler` + `ProblemDetails`.
2. **Inconsistent error logging** — `Utilities.ErrorLogging`/`ILogger` used in some services; `Console.WriteLine` in `DatasetController:194`; controllers often don't log at all.
3. **Inverted conditionals** — `TokenService` expiry (§1.2); guard-by-null anti-patterns.
4. **Sign convention bug** — negative `TotalExpense` in aggregates (§1.2).
5. **Side effects in read/compute paths** — `ForecastingJob` writing `company.CashBalance`.
6. **Magic numbers** — `50000m` base balance, `"60"` minutes, `90` horizon scattered; centralize in options.
7. **No input validation on financial fields** — `CreateCompanyDto`, `CreateScenarioEventDto` accept negatives/extremes (add data annotations / FluentValidation).
8. **Client-side pagination/filtering** — push `Skip/Take/Where` into SQL.
9. **Per-call `HttpClient`/`SmtpClient`** — use `IHttpClientFactory` / pooled SMTP.
10. **Blocking startup** — `.Wait()` seeding in `Program.cs`.
11. **Auth gaps** — missing `[Authorize]` on `ScenariosController`, `ContextController`, webhook controllers; anonymous `ResetPassword`, `RegisterAdmin`, seed endpoints.
12. **Tenancy enforced ad-hoc** — add a global EF `CompanyId` query filter instead of per-query predicates.

---

## 7. Frontend review (Angular)

### 7.1 Services (HTTP + state)
| Service | Methods | Talks to |
|---------|---------|----------|
| `auth.service` | `login`, `register`, `logout`, `getProfile`, `updateCashThreshold`, `getRole` | `api/Account` |
| `token.service` | `setToken`, `getToken`, `removeToken`, `isAuthenticated` | localStorage |
| `alert.service` | `getAllAlerts`, `getUnreadAlerts`, `markAsRead`, `applyRecommendation`, `sendAlertEmail` | `api/alerts` |
| `alert-notification.service` | SignalR subscription + `ngOnDestroy` | `FinSightHub` |
| `signalr.service` | connect/subscribe | `FinSightHub` |
| `forecast.service` | `getLatestForecast`, `generateForecast`, `markInvoiceAsPaid`, `advanceTime` | `api/Forecast`, `api/dataset` |
| `scenario.service` | `createScenario`, `getScenario`, `getAllScenarios`, `addEvent`, `patchEvent`, `deleteEvent`, `simulate`, `pollResult`, `updateStatus` | `api/scenarios` |
| `dataset.service` | `getTransactions`, `ingestDataset` | `api/dataset` |
| `company.service` / `user.service` / `admin.service` | CRUD + `getDashboard` | admin APIs |
| `chat.service` | `ask` | `api/chat` |
| `notification.service` | `notify/info/success/warning/danger` | UI toasts |
| `theme.service` | `toggleTheme`, `setTheme` | light/dark |
| `dashboard-state.service` | shared dashboard state | in-memory |

🟡 Notes: `forecast.service` mixes forecast + invoice + dataset concerns (name vs responsibility). `scenario.service.pollResult` implies polling on top of SignalR — confirm it's not double-fetching. `notification.service` vs `alert-notification.service` are different concerns (toasts vs server alerts) — names invite confusion.

### 7.2 Components / pages
- **Auth:** `login`, `register` → `AuthGuard` protects `/app/**`.
- **Shell:** `DashboardLayoutComponent` + `sidebar` (role-based menu via `getRole()`) + `header`.
- **CFO user:** `dashboard`, `cash-flow-chart`, `cfo-explanation`, `alerts-page`/`alerts-list`/`alert-card`, `invoices`, `upload`, `dataset-viewer`, `assistant`/`chat-widget`, `scenario-simulator` (`scenario-list`, `scenario-builder`, `scenario-results`, `investor-comparison`, `scenario-comparison-chart`, event/hire/investor forms).
- **Admin:** `admin-dashboard`, `company`, `user`.
- **Realtime:** `notification-overlay` + `alert-notification.service` render pushed alerts.

🔴 Client-side role gating (`sidebar` shows admin menu by `getRole()`) must be backed by server authorization — currently several backend endpoints aren't (§6).

---

## 8. Architecture

### 8.1 Layered / component view
```mermaid
flowchart TB
    subgraph FE["Angular SPA"]
        UI[Components/Pages]
        SVC[Services + RxJS]
        SR1[SignalR client]
        UI --> SVC --> API
        SR1 -. realtime .- HUB
    end
    subgraph BE["ASP.NET Core API"]
        API[Controllers]
        BLL[Services / Business Logic]
        REPO[Repositories + UnitOfWork]
        HUB[SignalR FinSightHub]
        JOB[Hangfire ForecastingJob]
        API --> BLL --> REPO --> DB[(SQL Server)]
        JOB --> BLL
        BLL --> HUB --> SR1
    end
    subgraph EXT["External AI"]
        NIX[Nixtla TimeGPT]
        LF[LangFlow webhooks]
        AN[Anthropic Claude]
    end
    BLL --> NIX
    BLL --> LF
    LF -. callback .-> API
    BLL --> AN
```

### 8.2 Forecast generation sequence
```mermaid
sequenceDiagram
    participant U as User/Hangfire
    participant FC as ForecastController
    participant FJ as ForecastingJob
    participant DB as SQL Server
    participant NX as Nixtla TimeGPT
    participant LF as LangFlow
    U->>FC: POST /Forecast/generate
    FC->>FJ: ExecuteAsync(companyId)
    FJ->>DB: read DailyAggregatedTransactions ≤ SimulatedToday
    FJ->>FJ: accumulate balance (base 50000)
    FJ->>NX: GenerateForecastAsync(series,h=90)
    NX-->>FJ: mean[] forecast
    FJ->>DB: save Forecast + DataPoints
    alt risk >= Medium
        FJ->>DB: AddDangerAlert
    end
    FJ->>LF: TriggerCfoAnalysisAsync(forecastId)
    LF-->>FC: POST /webhooks/langflow/cfo-alerts (AI text + alerts)
    FC->>DB: update Forecast.AIExplanation
    FC-->>U: (SignalR push new alert/forecast)
```

### 8.3 Scenario simulation sequence
```mermaid
sequenceDiagram
    participant U as User
    participant SC as ScenariosController
    participant SF as ScenarioForecastService
    participant GEN as ScenarioTransactionGenerator
    participant LF as LangFlow
    U->>SC: POST /scenarios (+ events)
    U->>SC: POST /scenarios/{id}/simulate
    SC->>SF: BuildScenarioForecastAsync(id)
    SF->>GEN: GenerateDeltas(event) per active event
    SF->>SF: apply cumulative deltas over horizon
    SF-->>SC: ScenarioForecast (JSON balances)
    SC->>LF: TriggerScenarioAnalysisAsync
    LF-->>SC: POST /webhooks/langflow/scenario-results
    U->>SC: GET forecast/{id}/result (poll)
```

---

## 9. User flows

### 9.1 CFO (Owner) flow
```mermaid
flowchart LR
    A[Register company] --> B[Login → JWT]
    B --> C[Upload bank CSV / invoices]
    C --> D[Dataset aggregated daily]
    D --> E[Generate forecast]
    E --> F[Dashboard: cash 30/60/90 + risk]
    F --> G{Low-cash risk?}
    G -- yes --> H[Alert + AI CFO explanation]
    F --> I[Build what-if scenario]
    I --> J[Simulate → compare balances]
    F --> K[Ask AI assistant RAG chat]
```

### 9.2 Admin flow
```mermaid
flowchart LR
    A[Login as Admin] --> B[Admin dashboard KPIs]
    B --> C[Manage companies CRUD]
    B --> D[Manage users CRUD]
```

### 9.3 "Simulated time" demo model
The app forecasts over a **fixed historical dataset** using `Company.SimulatedToday` as a movable "now". `POST /dataset/advance-time` steps the clock forward; `ForecastingJob` only reads `DailyAggregatedTransactions` up to `SimulatedToday`, so each advance produces a fresh forecast as if time passed. This is central to demos — keep it in mind when reading date logic.

---

## 10. Prioritized cleanup roadmap

1. **Correctness bugs:** `TokenService` expiry inversion, `TransactionService` expense sign, `ForecastingJob` hardcoded balance, `ScenarioForecastService` unscoped base forecast, `ForecastController` unhandled `AggregateException`.
2. **Security (see other report):** auth attributes, IDOR check, CORS, secrets, webhook secret.
3. **Delete dead code** (§4) — removes ~700+ lines and the ambiguity it creates.
4. **De-duplicate** (§5) — one LangFlow client, one pagination DTO, shared CSV base.
5. **Cross-cutting** — global exception middleware + consistent logging; global tenancy query filter; input validation; push pagination/filtering into SQL; `IHttpClientFactory`/async seeding.

---

*Prepared by static review; no source files were modified. Method behaviours were read directly from source except a few standard CRUD service bodies, which were confirmed at the endpoint/signature level and noted as such.*
