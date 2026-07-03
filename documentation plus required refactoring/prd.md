#  FinSight Product Requirements Document (PRD)

## 1. Product Overview
**FinSight** is an intelligent, AI-driven financial management and forecasting platform designed for small to medium-sized enterprises (SMEs). It provides business owners with real-time visibility into their cash flow, automates transaction categorization, predicts future liquidity using advanced machine learning, and offers strategic financial advice through an autonomous "AI CFO" agent.

### 1.1 Vision
To eliminate cash flow surprises for SMEs by transforming raw accounting data into proactive, actionable financial intelligence.

---

## 2. Target Audience
*   **Business Owners / Founders:** Need high-level visibility into runway, cash flow health, and strategic recommendations without digging into spreadsheets.
*   **Accountants / Finance Managers:** Require detailed transaction tracking, invoice management, and scenario simulation tools to plan for hiring or capital expenditures.

---

## 3. Core Features & Requirements

### 3.1 Data Ingestion & Management
*   **Bank Statement Import:** Users must be able to upload bank statements (CSV format). The system must automatically parse and ingest these transactions.
*   **Invoice & Bill Tracking:** Users must be able to upload and manage Accounts Receivable (Invoices) and Accounts Payable (Bills).
*   **Transaction Categorization:** The system must automatically categorize incoming transactions (e.g., Revenue, Payroll, Operations) and determine cost behavior (Fixed vs. Variable).

### 3.2 Predictive Cash Flow Forecasting
*   **Machine Learning Integration:** The system must integrate with Nixtla's TimeGPT to generate a 90-day cash flow forecast based on historical transaction data and pending invoices.
*   **Nightly Batch Processing:** A background job (Hangfire) must run nightly to update forecasts for all active companies.
*   **Threshold Monitoring:** Users can define a "Cash Threshold" (minimum safe liquidity). The system must monitor the forecast against this threshold.

### 3.3 AI CFO & Autonomous Alerts
*   **Proactive Alerts:** If the forecast predicts cash dropping below the defined threshold, the system must generate an alert (Critical, Warning, or Info) and notify the user via email and a real-time web notification (SignalR).
*   **LangFlow Orchestration:** The system must trigger an autonomous LangFlow agent to analyze the forecast anomaly, determine the root cause, and formulate a strategic recommendation (e.g., "Delay equipment purchase").
*   **Conversational Assistant:** A chat interface must allow users to query their financial data ("What is my runway?", "Why did expenses spike in May?") using an LLM (Anthropic Claude).

### 3.4 Scenario Simulation (What-If Analysis)
*   **Scenario Builder:** Users must be able to simulate business decisions before making them. Supported scenarios include:
    *   *Hiring:* Adding new headcount with specific salaries and start dates.
    *   *Investments:* Simulating capital injections (e.g., Series A funding).
    *   *Custom Events:* Simulating one-off large expenses or revenue windfalls.
*   **Impact Analysis:** The system must generate a comparative forecast showing the "Baseline" cash flow versus the "Simulated" cash flow.

---

## 4. System Architecture

### 4.1 Technology Stack
*   **Backend:** .NET 8 Web API (C#)
*   **Frontend:** Angular (TypeScript, HTML, CSS)
*   **Database:** SQL Server (Entity Framework Core)
*   **Real-time Communication:** SignalR
*   **Background Jobs:** Hangfire
*   **AI/ML Integrations:**
    *   *Forecasting:* Nixtla TimeGPT
    *   *LLM:* Anthropic Claude (via direct API)
    *   *Agent Orchestration:* LangFlow

### 4.2 Security & Authentication
*   **Authentication:** JWT-based authentication.
*   **Role-Based Access Control (RBAC):** Roles including `Admin`, `Owner`, and `Accountant` to restrict access to sensitive financial data.

---

## 5. Non-Functional Requirements
*   **Real-time Responsiveness:** Alert updates and forecast completion events must be pushed to the active frontend clients instantly without requiring a page refresh.
*   **Data Integrity:** Financial transactions must be handled with transactional consistency using the Unit of Work pattern.
*   **Scalability:** The nightly forecasting job must be capable of processing hundreds of company profiles asynchronously without blocking the main web server threads.

---

## 6. Future Roadmap (Post-V1)
*   Direct Plaid or Stripe integration for automated, real-time transaction syncing.
*   Multi-currency support for international operations.
*   Exporting forecast reports to PDF/Excel for board meetings.
