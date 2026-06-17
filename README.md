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

## 4. Development Roadmap & Step-by-Step Implementation

This project will be executed in 5 distinct phases to ensure a smooth pipeline from data ingestion to AI insight generation.

### Phase 1: Foundation & Data Ingestion 
* **Step 1.1:** Setup ASP.NET Core Web API and SQL Server database using EF Core Code-First Migrations based on the schema above.
* **Step 1.2:** Implement JWT Authentication & Authorization (Roles: Owner, Accountant).
* **Step 1.3:** Build the Company & User Management endpoints.
* **Step 1.4:** Build the **CSV Upload Engine** using `CsvHelper`. 
  * *Workflow:* Endpoint receives CSV -> Parses rows -> Normalizes to `Type` and `Amount` -> Saves to `TRANSACTION` table.
* **Step 1.5:** Implement a basic Rule-Based Categorization engine in C# to auto-assign Categories based on the `Description` string.

### Phase 2: The Forecasting Engine 
* **Step 2.1:** Create a C# Service to aggregate historical transaction data into daily/weekly time-series arrays.
* **Step 2.2:** Integrate the **Nixtla TimeGPT API**.
  * *Workflow:* Send aggregated array to TimeGPT -> Receive 90-day predictions -> Extract 30/60/90 day markers.
* **Step 2.3:** Save the TimeGPT predictions into the `FORECAST` table.

### Phase 3: The AI CFO Intelligence 
* **Step 3.1:** Integrate the **Claude 3.5 Sonnet / OpenAI API**.
* **Step 3.2:** Build the **Nightly CFO Agent** (using Hangfire/BackgroundService).
  * *Workflow:* Read latest TimeGPT Forecasts + Recent Transactions -> Inject into a strict LLM Prompt -> Generate `AIExplanation` for the forecast and detect risks.
* **Step 3.3:** Populate the `ALERT` table automatically if the LLM detects high burn rate or if `Cash90Days` falls below `CashThreshold`. Include `SuggestedAction`.

### Phase 4: Chat & Reporting 
* **Step 4.1:** Build the **AI Financial Assistant (Chat)** endpoint.
  * *Workflow:* User asks question -> Backend queries DB for context (RAG) -> LLM answers based purely on the company's financial data. Save to `CHAT_HISTORY`.
* **Step 4.2:** Integrate **QuestPDF** to generate the "Weekly CFO Brief" PDF. Design the template to include the KPIs, top alerts, and the AI's 90-day cash explanation.

### Phase 5: Frontend Integration & Polish 
* **Step 5.1:** Export the React components and UI from the **Lovable** simulation.
* **Step 5.2:** Connect the Lovable React frontend to the ASP.NET Core APIs using Axios/Fetch.
* **Step 5.3:** Wire up the Chart.js instances to display actual historical data seamlessly merging into the dotted-line TimeGPT forecast data.
* **Step 5.4:** End-to-end testing, bug fixing, and final presentation preparation.

---

## 5. Setup Instructions (Local Development)

*(To be filled out during execution: Requires .NET 10 SDK, SQL Server, Node.js, and API keys for OpenAI/Claude and TimeGPT)*
