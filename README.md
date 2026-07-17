# FinSight: AI-Powered Virtual CFO for SMEs

FinSight is a forward-looking financial intelligence platform designed for Small and Medium Enterprises (SMEs). Unlike traditional accounting software that only looks backward, FinSight acts as an always-on Virtual CFO. It connects to financial data, predicts cash flow using advanced time-series forecasting (TimeGPT), and translates complex data into actionable, plain-English insights using Large Language Models (Claude 3.5 Sonnet / OpenAI).

---

## 1. Project Overview & Core Value Proposition

**The Problem:** 85% of SMEs have no financial analyst, leading to decisions made without data. Cash flow crises kill 82% of small businesses because owners see the problem too late.

**The Solution:** FinSight ingests financial data (CSV/Integrations), categorizes transactions, and provides:
* **90-Day Cash Flow Forecasting:** Powered by TimeGPT to spot cash shortages before they happen.
* **Risk Detection & Alerts:** Automated anomaly detection (e.g., sudden expense spikes).
* **AI CFO Recommendations:** LLM-generated actionable advice based on numeric forecasts.
* **Natural Language Chat:** "Why did our profit decrease this month?"
* **Weekly Executive Briefs:** Automated PDF CFO reports.

---

## 2. Architecture & Tech Stack

The project utilizes a modern, decoupled architecture:

* **Frontend:** React (Prototyped & simulated via Lovable) / TailwindCSS / Chart.js
* **Backend:** ASP.NET Core Web API (C#)
* **Database:** SQL Server with Entity Framework (EF) Core
* **Forecasting Engine:** Nixtla TimeGPT (via REST API) for numeric time-series prediction
* **Intelligence Engine:** Anthropic Claude 3.5 Sonnet or OpenAI API for narrative generation
* **Reporting:** QuestPDF (C#) for generating Weekly CFO Briefs
* **Background Jobs:** Hangfire or Quartz.NET for running nightly forecasting and alert generation

---

## 3. Database ERD & Schema Design

Based on the provided ERD, the relational schema has been refined to better support real-world financial data, LLM contexts, and TimeGPT requirements.

### Schema Evaluation & Additions

Your proposed ERD is excellent and well-structured. I recommend the following minor additions to make it production-ready and fully aligned with your AI features:
1. **TRANSACTION:** Added `VendorCustomer` and `Description` (bank text). Real-world CSVs always have raw descriptions that the AI must parse.
2. **FORECAST:** TimeGPT outputs continuous time-series arrays, not just 30/60/90 static numbers. It's better to store forecasts row-by-row (`ForecastDate`, `TargetDate`, `MetricType`) or keep your structure but add bounds. We will keep your structure but add `RevenuePredicted` and `ExpensePredicted` for better chart rendering.
3. **ALERT:** Added `SuggestedAction` to deliver the "CFO Recommendation" feature directly with the alert.
4. **CHAT_HISTORY:** Added `SessionId` so the AI remembers context in a continuous conversation rather than isolated questions.

### Final Schema Entities

* **COMPANY**
  * `CompanyId` (PK)
  * `Name`, `Industry`, `EmployeeCount`, `Description`
  * `CashBalance` (Current snapshot)
  * `CashThreshold` (For triggering low-cash alerts)
  * `CreatedAt`

* **USER** (Managed via ASP.NET Core Identity)
  * `UserId` (PK)
  * `CompanyId` (FK)
  * `FullName`, `Email`, `PasswordHash`, `Role` (Owner, Accountant, Admin), `CreatedAt`

* **TRANSACTION** (The raw financial data)
  * `TransactionId` (PK)
  * `CompanyId` (FK)
  * `Date`
  * `Type` (Revenue / Expense)
  * `Amount`
  * `Category` (e.g., Software, Payroll, Rent)
  * `Description` *(NEW - The raw bank description, e.g., "ACH STRIPE")*
  * `VendorCustomer` *(NEW - Extracted entity, e.g., "Stripe")*

* **FORECAST** (Populated nightly by TimeGPT)
  * `ForecastId` (PK)
  * `CompanyId` (FK)
  * `ForecastDate` (When the prediction was made)
  * `Cash30Days`, `Cash60Days`, `Cash90Days` (Predicted cash balances)
  * `Revenue30Days`, `Expense30Days` *(NEW - To show on dashboard)*
  * `RiskLevel` (Low, Medium, High)
  * `AIExplanation` (LLM-generated text explaining the forecast)

* **ALERT** (The CFO Monitoring Agent output)
  * `AlertId` (PK)
  * `CompanyId` (FK)
  * `AlertType` (Anomaly, LowCash, TrendReversal)
  * `Severity` (Info, Warning, Critical)
  * `Message` (e.g., "Marketing expenses spiked 40% this week.")
  * `SuggestedAction` *(NEW - e.g., "Review active ad campaigns to reduce burn.")*
  * `IsRead` (Boolean)
  * `CreatedAt`

* **CHAT_HISTORY** (For the AI Financial Assistant)
  * `ChatId` (PK)
  * `CompanyId` (FK)
  * `CreatedByUserId` (FK)
  * `SessionId` *(NEW - For conversational memory)*
  * `Question`
  * `AIResponse`
  * `CreatedAt`

---

## 4. Development Roadmap & Jira Task Mapping

This project is executed in 5 distinct phases, fully mapped to the Jira `KAN` workspace to ensure a smooth, decoupled pipeline from data ingestion to AI insight generation.

### Phase 1: Foundation & Identity
* **[KAN-4] US-1.1: Initialize Clean Architecture Solution**
  * Create FinSight.Domain Project & Core Entities (KAN-20)
  * Create FinSight.Application Project & Install MediatR (KAN-21)
  * Create FinSight.Infrastructure Project & Configure DI (KAN-22)
  * Create FinSight.Api Web API Project & Setup Swagger (KAN-23)
* **[KAN-5] US-1.2: Set up Entity Framework Core & SQL Server**
  * Define ApplicationDbContext (KAN-24)
  * Configure Entity Fluent API mappings (KAN-25)
  * Create Initial Migration & Update Database (KAN-26)
* **[KAN-6] US-1.3: Implement JWT Authentication & Identity**
  * Setup ASP.NET Core Identity in DbContext (KAN-27)
  * Implement IAuthService (Register/Login) (KAN-28)
  * Configure JWT Bearer options (KAN-29)

### Phase 2: Data Ingestion & Categorization
* **[KAN-7] US-2.1: Design CSV Parsing Abstraction**
  * Define ICsvParserService interface (KAN-30)
  * Install and configure CsvHelper (KAN-31)
* **[KAN-8] US-2.2: Build Bank Transaction Import Endpoint**
  * Create Transaction DTOs and CsvMap (KAN-32)
  * Implement BankStatementCsvParser (KAN-33)
  * Create UploadTransactionsCommand (KAN-34)
  * Create Transaction API Controller endpoint (KAN-35)
* **[KAN-9] US-2.3: Build Invoice (AR/AP) Import Endpoint**
  * Create Invoice_Bill DTOs and CsvMap (KAN-36)
  * Implement InvoiceCsvParser (KAN-37)
  * Create UploadInvoicesCommand (KAN-38)
  * Create Invoice API Controller endpoint (KAN-39)
* **[KAN-10] US-2.4: Implement Cost Behavior Categorization Engine**
  * Define ITransactionCategorizer interface (KAN-40)
  * Implement Keyword-based rules engine (KAN-41)
  * Assign CostBehavior (Fixed/Variable) (KAN-42)
  * Write Unit Tests for Categorization (KAN-43)

### Phase 3: The TimeGPT Forecasting Engine
* **[KAN-11] US-3.1: Abstraction for Forecasting Service**
  * Define IForecastingService interface (KAN-44)
  * Set up HTTP Client for Nixtla TimeGPT (KAN-45)
  * Implement NixtlaTimeGptClient (KAN-46)
* **[KAN-12] US-3.2: Aggregate Cash Flow Data for TimeGPT**
  * Implement GetForecastInputQuery (KAN-47)
  * Integrate open AR/AP into timeline (KAN-48)
  * Format TimeGPT JSON payload (KAN-49)
* **[KAN-13] US-3.3: Implement Nightly Forecasting Job**
  * Install and configure Hangfire (KAN-50)
  * Create ForecastingJob class (KAN-51)
  * Parse TimeGPT response and save to DB (KAN-52)

### Phase 4: The AI CFO Intelligence
* **[KAN-14] US-4.1: Abstraction for LLM Service**
  * Define ILLMService interface (KAN-53)
  * Set up HTTP Client for LLM Provider (Claude/OpenAI) (KAN-54)
  * Implement concrete LLM service (KAN-55)
* **[KAN-15] US-4.2: Build the CFO Monitoring Agent**
  * Create CFOAgentJob (Hangfire) (KAN-56)
  * Build the CFO Prompt Template (KAN-57)
  * Parse LLM output into structured JSON (KAN-58)
  * Save resulting insights to ALERT table (KAN-59)

### Phase 5: Frontend Integration & Polish
* **[KAN-16] US-5.1: Create Global State Management**
  * Initialize Angular/React project (Vite / Lovable) (KAN-60)
  * Setup Zustand/Redux for Authentication (KAN-61)
  * Configure Axios interceptors (KAN-62)
* **[KAN-17] US-5.2: Render 90-Day Cash Flow Chart**
  * Fetch forecast data from API (KAN-63)
  * Map data to Chart.js structure (KAN-64)
  * Configure Chart.js visual options (KAN-65)
* **[KAN-18] US-5.3: Display CFO Actionable Alerts**
  * Fetch alerts data from API (KAN-66)
  * Build AlertCard component (KAN-67)
  * Wire up SuggestedAction buttons (KAN-68)

---

## 5. Running the Full Stack with Docker

The entire application — SQL Server, LangFlow (with the 3 flows pre-loaded), the
.NET 10 API, and the Angular frontend — runs as one Docker Compose stack. The
backend automatically applies EF Core migrations and seeds the database on
startup, so no manual DB setup is required.

### Prerequisites
- Docker Desktop / Docker Engine with the Compose plugin

### Steps
```bash
cp .env.example .env
# For a local run set DOMAIN=localhost and ASPNETCORE_ENVIRONMENT=Development
# (Development enables Swagger + seeds the demo login testuser / Test123!),
# then fill in the secrets.
docker compose up -d --build
```

Services come up in dependency order and report health:

```
db → langflow-init → langflow → backend → frontend → caddy
```

Watch progress with `docker compose ps` and `docker compose logs -f backend langflow`.

### Access (local)
- App (direct HTTP, bypasses TLS): <http://localhost:8088>
- App via Caddy (local CA cert): <https://localhost>
- Backend API health: <http://localhost:8088/api/health> (full dependency report)
- Swagger (Development only): reachable through the backend container

### Components / ports
| Service | Image / build | Purpose | Published |
|---|---|---|---|
| `db` | mssql/server:2022 | SQL Server | internal |
| `langflow` | langflowai/langflow | AI orchestration (3 flows) | internal |
| `backend` | ./BackEnd | .NET 10 Web API :8080 | internal |
| `frontend` | ./FrontEnd | Angular + nginx :80 | 8088 (debug) |
| `caddy` | caddy:2 | HTTPS edge | 80, 443 |

Secrets are supplied only via `.env` (gitignored). LangFlow flow copies are
secret-injected at startup by `LangFlow/inject-secrets.sh` (LLM key, backend
URL, webhook secret) — the committed flows in `LangFlow/flows/` contain no keys.

## 6. Deploying to Azure (live, HTTPS)

See [`deploy/azure-vm-setup.md`](deploy/azure-vm-setup.md) for the always-on
single-VM deployment (Ubuntu + Docker, Caddy auto-TLS via Let's Encrypt). Quick
start from a machine with the Azure CLI logged in:

```bash
bash deploy/provision.sh          # creates the VM, opens 80/443, installs Docker
# then on the VM: clone, cp .env.example .env, edit, docker compose up -d --build
```

To **view, edit, cancel, or repeat** an existing deployment (and reuse the pattern
for a similar app), see the [`deploy/RUNBOOK.md`](deploy/RUNBOOK.md).
