# FinSight Codebase Guide: Developer Onboarding & Architecture Report

The FinSight platform is an AI-powered Virtual CFO application designed for Small and Medium Enterprises (SMEs). This document provides an onboarding guide and architectural breakdown. It delineates the codebase structure, module relationships, local installation procedures, and required architectural refinements.

> [!NOTE]
> **Codebase Metrics:** As of the latest analysis, the active application code spans approximately **9,631 lines of code** across C#, TypeScript, HTML, and CSS (excluding node modules, binaries, and object files).

---

## 1. High-Level Overview & Tech Stack

FinSight aggregates historical financial transactions, generates cash flow forecasts, and employs agentic workflows to alert business owners of financial risks in natural language. It also features a "Scenario Simulator" to test hypothetical financial decisions and a "Virtual CFO Chat" for on-demand RAG-powered financial advice.

### Technology Stack
*   **Frontend**: Angular SPA (version 19) utilizing TailwindCSS, Chart.js (`ng2-charts`), and Reactive Forms.
*   **Backend**: ASP.NET Core Web API (C# version 10.0).
*   **Database**: SQL Server LocalDB, accessed via Entity Framework Core (EF Core).
*   **Forecasting Engine**: Nixtla TimeGPT (accessed via REST API v2) for time-series cash flow forecasting.
*   **Orchestration / Intelligence Agent**: Langflow, managing custom tool calling and execution with Groq-hosted Llama 3 models.
*   **Scheduling**: Hangfire, utilized to schedule and trigger daily forecasting runs.

---

## 2. Architecture & Relational Diagrams

The interaction of the system's components is represented by the following system architecture, database schema, data orchestration flow, and C# class hierarchy diagrams.

### 2.1. System Architecture Diagram
The diagram below illustrates the interactions between the Angular client, ASP.NET Core backend, and external microservices. The Frontend communicates with the Backend via a proxy, while the Backend coordinates with the Database, TimeGPT, and the Langflow Agent.

```mermaid
graph TD
    subgraph "Client Layer"
        Angular["Angular Frontend (Port 4200)"]
    end

    subgraph "Application Layer"
        API["C# Web API (Port 7124)"]
        Hangfire["Hangfire Dashboard (Scheduler)"]
    end

    subgraph "Database Layer"
        DB[("SQL Server (LocalDB)")]
    end

    subgraph "External AI Services"
        TimeGPT["Nixtla TimeGPT API v2"]
        LangFlow["Langflow Microservice (Port 7860)"]
        Groq["Groq API (Llama 3)"]
    end

    Angular -->|"/api requests via proxy.conf.json"| API
    API <--> DB
    Hangfire -->|Triggers Forecasting Job| API
    API -->|Aggregates & Sends Data| TimeGPT
    API -->|Push/Pull Prompts & Context| LangFlow
    LangFlow -->|Groq API Calls| Groq
    LangFlow -->|POST Alerts Webhook| API
```

### 2.2. Database Entity Relationship Diagram (ERD)
The database schema maps financial historical data, daily aggregations, predictive forecasts, system security, and AI-generated insights. Recently added entities include Scenarios, Scenario Events, and Scenario Results for hypotheticals.

```mermaid
erDiagram
    COMPANY ||--o{ APPLICATION_USER : "has"
    COMPANY ||--o{ TRANSACTION : "records"
    COMPANY ||--o{ INVOICE_BILL : "tracks"
    COMPANY ||--o{ FORECAST : "receives"
    COMPANY ||--o{ ALERT : "triggers"
    COMPANY ||--o{ CHAT_HISTORY : "retains"
    COMPANY ||--o{ DAILY_AGGREGATED_TRANSACTION : "aggregates"
    COMPANY ||--o{ SCENARIO : "simulates"

    APPLICATION_USER ||--o{ CHAT_HISTORY : "asks"
    FORECAST ||--o{ FORECAST_DATA_POINT : "contains"
    
    SCENARIO ||--o{ SCENARIO_EVENT : "contains"
    SCENARIO ||--o| SCENARIO_RESULT : "yields"
    SCENARIO_RESULT ||--o{ SCENARIO_ALERT : "triggers"

    COMPANY {
        int CompanyId PK
        string Name
        decimal CashBalance
        decimal CashThreshold
    }

    FORECAST {
        int ForecastId PK
        int CompanyId FK
        decimal Cash30Days
        decimal Cash60Days
        decimal Cash90Days
        byte RiskLevel "Low / Medium / High"
    }

    SCENARIO {
        int Id PK
        string Name
        byte ScenarioType
        byte Status
    }

    SCENARIO_EVENT {
        int Id PK
        int ScenarioId FK
        byte EventType
        decimal OneTimeAmount
        decimal RecurringAmount
    }
```

### 2.3. System Orchestration Sequence Diagrams

The system utilizes two distinct AI Orchestration architectures depending on the task:
1.  **The "Push" Method (Virtual CFO Chat):** For latency-sensitive chat interactions, the `.NET Core` Backend pre-fetches all database context (Company Info, 30/60/90 Day Forecasts, and latest 10 Alerts) and "pushes" it inside a massive enriched prompt directly to Langflow. This prevents Langflow from making slow circular API calls.
2.  **The "Pull" Method (Scenario Simulator):** For massive, asynchronous tasks (like the Scenario Simulator), the backend triggers a Langflow webhook and frees the user's thread. Langflow then uses "Custom Tools" (API Request nodes) to iteratively "pull" data from internal backend controllers (`ScenarioContextController`) before posting a final result.

> [!IMPORTANT]
> **SSRF Protection:** Because Langflow's "Pull" method relies on internal `API Request` nodes querying `localhost:7124` or `127.0.0.1:5023`, you **must** configure the `LANGFLOW_SSRF_ALLOWED_HOSTS` environment variable, or Langflow's security mechanisms will block the internal network calls.

---

## 3. Module Breakdown & Repository Analysis

The local code contains three main modules: the **Backend API**, the **Angular Frontend**, and the **Python LangFlow Integration Scripts**.

### 3.1. Local & Remote Branch Mapping
The repository features remote-tracking branches representing active features:
1.  **`main`**: The stable branch containing the initial JWT authentication setup and basic entity models.
2.  **`feature/Alerts`**: Incorporates frontend layout modifications, CSV parsing logic, and alerting endpoints.
3.  **`feature/langflow-cfo-integration`**: Implements the orchestrator communication layer and RAG setup.
4.  **`feature/nixtla-v2-and-optimizations`** (Active Development): Contains V2 Nixtla integration, transaction aggregation, UI dataset viewer enhancements, Scenario Simulator endpoints, and the ChatService token-optimized push architectures.

---

### 3.2. Code Module Directory Structures

#### Backend Directory (`/BackEnd/BackEnd`)
*   **Models**: Defines database entities. Holds `Company.cs`, `Forecast.cs`, `Alert.cs`, and the newly added `/Scenarios` folder containing `Scenario.cs`, `ScenarioEvent.cs`, and `ScenarioResult.cs`.
*   **Context**: Houses the EF Core `FinSightContext.cs`, configuring relationships, indices, and constraints.
*   **Repositories**: Implements Unit of Work and Repositories to decouple database transactions from business services.
*   **Services**: Implements core business logic.
    *   `ChatService.cs`: Generates context-rich enriched prompts (Forecast + Alerts + Context) to execute lightning-fast Langflow calls without infinite token bloat.
    *   `LangFlowOrchestratorClient.cs`: Handles standard and RAG API interactions with the Langflow server.
    *   `ForecastingJob.cs`: Hangfire-scheduled job for daily TimeGPT updates.
*   **Controllers**: Handles Web API routing.
    *   `AlertsController.cs`: Manages standard user alerts with JWT authorization.
    *   `ScenarioAgentToolsController.cs` & `ScenarioContextController.cs`: Internal, dedicated endpoints specifically built to allow the Langflow agent to fetch data asynchronously.
    *   `AgentWebhookController.cs`: Accepts finalized insights/analysis from Langflow and commits them to SQL Server.
*   **Infrastructure/Forecasting**: Houses `NixtlaTimeGptClient.cs` for external AI time-series predictions.

#### Frontend Directory (`/FrontEnd`)
*   **src/app/services**: Manages API communication. Contains `auth.service.ts`, `dataset.service.ts`, `forecast.service.ts`, and `chat.service.ts`.
*   **src/app/components**: Houses modular UI layouts.
    *   `/sidebar`: Left navigation bar (contains highly customized active-tab hover logic).
    *   `/chat-widget`: A global floating AI assistant bubble available across all protected routes.
    *   `/scenario-simulator`: Contains the `scenario-list`, `scenario-builder`, and `investor-comparison` sub-components for hypothetical financial tracking.
*   **proxy.conf.json**: Configures the dev-server proxy to route frontend `/api` requests to backend SSL port `7124` to bypass local CORS restrictions.

---

## 4. How to Setup and Run the Program Locally

Execute the following setup steps in order to spin up the local development environment. **Always boot bottom-up.**

### Step 1: Initialize the Databases
1. Ensure the **SQL Server LocalDB** instance named `(localdb)\MSSQLLocalDB` is running.
2. Verify the configuration settings in `/BackEnd/BackEnd/appsettings.json` under `ConnectionStrings:default`.
3. Apply migration to construct the local database schema:
   ```powershell
   dotnet ef database update
   ```

### Step 2: Configure Secret Keys & Environment Variables
Provide active API authorization keys in `/BackEnd/BackEnd/appsettings.json`:
*   `LangFlow:ApiKey`: Langflow API authorization key.
*   `LangFlow:WebhookUrl`: The endpoint URL generated by your active flow.
*   `ForecastingSettings:ApiKey`: Nixtla TimeGPT authorization token. 

> [!IMPORTANT]
> **SSRF Bypass for Langflow:** You must whitelist your local network for the Custom Tools to work. Run the following command before starting Langflow:
> `set LANGFLOW_SSRF_ALLOWED_HOSTS=127.0.0.1,localhost` (CMD) or `$env:LANGFLOW_SSRF_ALLOWED_HOSTS="127.0.0.1,localhost"` (PowerShell)

### Step 3: Run the Langflow Instance
1. Open a console window, navigate to the Python environment directory, activate it (`venv\Scripts\activate`), and set the SSRF variable.
2. Launch the orchestrator: `python -m langflow run`.
3. Open `http://localhost:7860` in the browser.

### Step 4: Run the ASP.NET Core API
1. Run the API from the command line inside the `/BackEnd/BackEnd` directory:
   ```powershell
   dotnet run --launch-profile "https"
   ```
2. The endpoint will be available at `https://localhost:7124`. The Swagger UI is situated at `https://localhost:7124/swagger/index.html`.

### Step 5: Start the Angular Web App
1. Open a terminal and navigate to the `/FrontEnd` directory.
2. Boot the local server:
   ```bash
   npm run start
   ```
3. Open your browser and navigate to `http://localhost:4200` to interact with the UI.

---

## 5. Architectural Critiques & Refinements Required

While significant leaps have been made (e.g., token-efficient Context Envelopes in `ChatService`), a few areas still require strict adjustments before a cloud production deployment:

### 5.1. Direct Injection of DbContext (Violation of SRP & DIP)
*   **The Issue**: Several legacy controllers inject `FinSightContext` directly and query tables.
*   **The Solution**: Refactor all data querying logic to utilize the repository abstractions exposed by `IUnitOfWork` to maintain testability.

### 5.2. Lack of Global Exception Handling
*   **The Issue**: Methods within controllers contain repeating try-catch blocks returning `StatusCode(500, ex.Message)`.
*   **The Solution**: Register an Exception Handling Middleware in the ASP.NET Core pipeline to log exceptions and return standardized error objects.

### 5.3. Webhook Authentication Security
*   **The Issue**: The `AgentWebhookController` currently lacks authorization guards to allow the Langflow backend to push data seamlessly. 
*   **The Solution**: In production, implement a shared HMAC secret or a Server-to-Server JWT verification protocol to prevent unauthorized endpoints from inserting fraudulent `Alerts` or `ScenarioResults` into the SQL Database.
