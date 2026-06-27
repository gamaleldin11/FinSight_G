# FinSight Codebase Guide: Developer Onboarding & Architecture Report

Welcome to the FinSight platform! This document serves as a comprehensive onboarding guide and architectural breakdown. It is designed to help you understand the codebase, the relationship between its modules, how to spin it up locally, and the technical refinements required to prepare the project for production.

---

## 1. High-Level Overview & Tech Stack

**FinSight** is an AI-powered Virtual CFO designed for Small and Medium Enterprises (SMEs). Traditional accounting platforms look backward; FinSight predicts future cash flows and leverages agentic workflows to alert business owners of potential crises in plain English.

### Technology Stack
*   **Frontend**: Angular (v19) SPA with TailwindCSS, Chart.js (`ng2-charts`), and Reactive forms.
*   **Backend**: ASP.NET Core 10.0 Web API (C#).
*   **Database**: SQL Server LocalDB, accessed via Entity Framework Core (EF Core).
*   **Forecasting Engine**: Nixtla TimeGPT (called via REST API) for time-series cash flow forecasting.
*   **Orchestration / Intelligence Agent**: LangFlow, managing custom tool calling and execution with Groq-hosted Llama 3 models.
*   **Scheduling**: Hangfire, used to schedule and trigger nightly forecasting runs.

---

## 2. Architecture & Relational Diagrams

To help you understand how the system's components interact, we have provided four core diagrams representing the system's architecture, database schema, data orchestration flow, and C# class hierarchy.

### 2.1. System Architecture Diagram
The diagram below illustrates how the different services fit together. The Frontend is decoupled and communicates with the Backend via a proxy, while the Backend coordinates with the DB, TimeGPT, and the LangFlow Agent microservice.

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
        TimeGPT["Nixtla TimeGPT API"]
        LangFlow["LangFlow Microservice (Port 7860)"]
        Groq["Groq API (Llama 3)"]
    end

    Angular -->|"/api requests via proxy.conf.json"| API
    API <--> DB
    Hangfire -->|Triggers Forecasting Job| API
    API -->|Aggregates & Sends Data| TimeGPT
    API -->|POST Trigger Analysis| LangFlow
    LangFlow -->|GET Context & Forecast Data| API
    LangFlow -->|Groq API Calls| Groq
    LangFlow -->|POST Alerts Webhook| API
```

### 2.2. Database Entity Relationship Diagram (ERD)
The relational schema maps financial historical data, predictive forecasts, system security, and AI-generated insights.

```mermaid
erDiagram
    COMPANY ||--o{ APPLICATION_USER : "has"
    COMPANY ||--o{ TRANSACTION : "records"
    COMPANY ||--o{ INVOICE_BILL : "tracks"
    COMPANY ||--o{ FORECAST : "receives"
    COMPANY ||--o{ ALERT : "triggers"
    COMPANY ||--o{ CHAT_HISTORY : "retains"

    APPLICATION_USER ||--o{ CHAT_HISTORY : "asks"

    COMPANY {
        int CompanyId PK
        string Name
        string Industry
        int EmployeeCount
        string Description
        decimal CashBalance
        decimal CashThreshold
        string CreatedBy
        DateTime CreatedAt
    }

    APPLICATION_USER {
        string Id PK
        int CompanyId FK
        string FullName
        string Email
        string UserName
    }

    TRANSACTION {
        int TransactionId PK
        int CompanyId FK
        DateTime Date
        string AccountNumber
        byte Type "Revenue / Expense"
        decimal Amount
        string Category
        string Description
        string VendorCustomer
        decimal Balance
        byte CostBehavior "Fixed / Variable"
        bool IsDeleted
    }

    INVOICE_BILL {
        int InvoiceBillId PK
        int CompanyId FK
        string InvoiceNumber
        DateTime IssueDate
        DateTime DueDate
        decimal Amount
        byte Type "Receivable / Payable"
        bool IsPaid
    }

    FORECAST {
        int ForecastId PK
        int CompanyId FK
        DateTime ForecastDate
        decimal Cash30Days
        decimal Cash60Days
        decimal Cash90Days
        decimal Revenue30Days
        decimal Expense30Days
        byte RiskLevel "Low / Medium / High"
        string AIExplanation
        bool IsDeleted
    }

    ALERT {
        int AlertId PK
        int CompanyId FK
        byte AlertType "Anomaly / LowCash / TrendReversal"
        byte Severity "Info / Warning / Critical"
        string Message
        string SuggestedAction
        bool IsRead
        bool IsDeleted
    }

    CHAT_HISTORY {
        int ChatId PK
        int CompanyId FK
        string CreatedByUserId FK
        string Question
        string AIResponse
        DateTime CreatedAt
    }
```

### 2.3. System Orchestration Sequence Diagram
The entire analytical pipeline operates as a **two-way loop**. The backend initiates the analysis, which triggers the AI Agent. The AI Agent then queries the backend for data before executing a webhook to save the final alerts.

```mermaid
sequenceDiagram
    autonumber
    participant Scheduler as Hangfire Scheduler
    participant Backend as C# ASP.NET Backend
    participant TimeGPT as Nixtla TimeGPT API
    participant DB as SQL Server
    participant Agent as LangFlow CFO Agent (Llama 3)

    Scheduler->>Backend: Trigger ForecastingJob
    Backend->>DB: Fetch past 30 days of daily transactions
    Backend->>TimeGPT: POST /v1/forecast (historical daily cash balances)
    TimeGPT-->>Backend: Return 90-day cash projections
    Backend->>DB: Save Forecast Record (Status: "Pending AI Explanation...")
    Backend->>Agent: POST /v1/run (payload: "Analyze health for Co X, Forecast Y")
    
    Note over Agent: The Agent starts its thought process
    Agent->>Backend: GET /api/context/company/X/summary (Custom Tool call)
    Backend-->>Agent: Returns Company Threshold & Cash Balance
    Agent->>Backend: GET /api/context/company/X/forecasts/latest (Custom Tool call)
    Backend-->>Agent: Returns forecast figures & ForecastId Y
    
    Note over Agent: Agent checks if forecast falls below threshold
    opt Risk Detected (Threshold Breach)
        Agent->>Backend: POST /api/webhooks/langflow/cfo-alerts (Custom Tool Webhook)
        Backend->>DB: Insert Alerts (AlertType.LowCash) & Update Forecast AIExplanation
    end
    Agent-->>Backend: Returns HTTP 200 (Workflow Done)
```

> [!IMPORTANT]
> **The Webhook Security Layer**: The webhook controller (`POST /api/webhooks/langflow/cfo-alerts`) is currently open for local testing. In production, this must be secured via a shared secret or a JWT signature verification scheme to prevent malicious callers from writing fake financial alerts.

### 2.4. Backend Class Diagram
This class diagram illustrates the dependency injection bindings in the backend's clean data access layer.

```mermaid
classDiagram
    class Program {
        +Main(args: string[])
    }

    class IUnitOfWork {
        <<interface>>
        +Forecasts: IForecastRepository
        +Alerts: IAlertRepository
        +Companies: IGenericRepository~Company~
        +Transactions: IGenericRepository~Transaction~
        +SaveChangesAsync(): Task~int~
        +ExecuteTransactionAsync(operation: Func~Task~): Task
    }

    class UnitOfWork {
        -_context: FinSightContext
        +Forecasts: IForecastRepository
        +Alerts: IAlertRepository
        +Companies: IGenericRepository~Company~
        +Transactions: IGenericRepository~Transaction~
        +SaveChangesAsync(): Task~int~
        +ExecuteTransactionAsync(operation: Func~Task~): Task
    }

    class IGenericRepository~T~ {
        <<interface>>
        +FindAsync(predicate): Task~IEnumerable~T~~
        +AddAsync(entity: T): Task
    }

    class GenericRepository~T~ {
        #_context: FinSightContext
        #_dbSet: DbSet~T~
        +FindAsync(predicate): Task~IEnumerable~T~~
        +AddAsync(entity: T): Task
    }

    class IAlertRepository {
        <<interface>>
        +AddDangerAlertAsync(companyId, riskLevel, threshold, createdBy): Task
    }

    class AlertRepository {
        +AddDangerAlertAsync(companyId, riskLevel, threshold, createdBy): Task
    }

    class ForecastingJob {
        -_unitOfWork: IUnitOfWork
        -_forecastingService: IForecastingService
        -_langFlowClient: ILangFlowOrchestratorClient
        +ExecuteAsync(): Task
    }

    IUnitOfWork <|.. UnitOfWork
    IGenericRepository <|.. GenericRepository
    IAlertRepository <|.. AlertRepository
    GenericRepository <|-- AlertRepository
    UnitOfWork --> IForecastRepository : exposes
    UnitOfWork --> IAlertRepository : exposes
    UnitOfWork --> IGenericRepository : exposes
    ForecastingJob --> IUnitOfWork : injects
    Program --> IUnitOfWork : registers
```

---

## 3. Module Breakdown & Repository Analysis

The local code is structured into three main modules: the **Backend API**, the **Angular Frontend**, and the **Python LangFlow Integration Scripts**.

### 3.1. Local & Remote Branch Mapping
If you run `git branch -a`, you will notice a set of remote-tracking branches. These represents distinct features currently in progress:

1.  **`main`**: The stable trunk, containing initial JWT auth setup and basic entity models.
2.  **`feature/KAN-172-KAN-175-KAN-177-unit-of-work`**: Implements the Repository and Unit of Work patterns for clean database operations.
3.  **`feature/jira-tasks-implementation`**: Introduces CSV parsing abstractions, `BankStatementCsvParser`, and the `CashFlowAggregationService`.
4.  **`feature/KAN-16-KAN-17-frontend`**: Initial bootstrapping of the Angular frontend (login forms, routing guard, auth interceptors).
5.  **`feature/Alerts`** (Current Local Checked-Out Branch): The main development branch. It incorporates frontend modifications, the CSV parsing implementations, and the core alerting endpoints (`AlertsController` and `TransactionsController`).
6.  **`feature/langflow-cfo-integration`**: Builds out the orchestrator communication layer, `DatabaseSeeder`, and Python scripting workspace.

---

### 3.2. Code Module Directory Structures

#### Backend Directory (`/BackEnd/BackEnd`)
*   [Models](file:///e:/Grad/FinSight/BackEnd/BackEnd/Models): Defines SQL database entities. Contains [Enums.cs](file:///e:/Grad/FinSight/BackEnd/BackEnd/Models/Enums.cs) for custom types (`AlertType`, `Severity`, `CostBehavior`).
*   [Context](file:///e:/Grad/FinSight/BackEnd/BackEnd/Context): Houses the EF Core [FinSightContext.cs](file:///e:/Grad/FinSight/BackEnd/BackEnd/Context/FinSightContext.cs), configuring relationships and constraint behaviors.
*   [Repositories](file:///e:/Grad/FinSight/BackEnd/BackEnd/Repositories): Implements Unit of Work and Repository classes to decouple database transactions from business services.
*   [Services](file:///e:/Grad/FinSight/BackEnd/BackEnd/Services): Implements concrete application algorithms, such as [ForecastingJob.cs](file:///e:/Grad/FinSight/BackEnd/BackEnd/Services/ForecastingJob.cs) and [TransactionCategorizer.cs](file:///e:/Grad/FinSight/BackEnd/BackEnd/Services/TransactionCategorizer.cs) (cost behavior classification).
*   [Controllers](file:///e:/Grad/FinSight/BackEnd/BackEnd/Controllers): Handles API routing.
    *   [ContextController.cs](file:///e:/Grad/FinSight/BackEnd/BackEnd/Controllers/ContextController.cs): Exposes read-only API points for the LangFlow Agent.
    *   [AgentWebhookController.cs](file:///e:/Grad/FinSight/BackEnd/BackEnd/Controllers/AgentWebhookController.cs): Endpoint hit by the Agent to persist alerts.
    *   [AlertsController.cs](file:///e:/Grad/FinSight/BackEnd/BackEnd/Controllers/AlertsController.cs) / [ForecastController.cs](file:///e:/Grad/FinSight/BackEnd/BackEnd/Controllers/ForecastController.cs) / [TransactionsController.cs](file:///e:/Grad/FinSight/BackEnd/BackEnd/Controllers/TransactionsController.cs): Main business entities REST controllers.
*   [Infrastructure/Forecasting](file:///e:/Grad/FinSight/BackEnd/BackEnd/Infrastructure/Forecasting): Contains [NixtlaTimeGptClient.cs](file:///e:/Grad/FinSight/BackEnd/BackEnd/Infrastructure/Forecasting/NixtlaTimeGptClient.cs) to process forecasting. If no API key is specified, it runs a regression simulation fallback.
*   [Program.cs](file:///e:/Grad/FinSight/BackEnd/BackEnd/Program.cs): Bootstraps the application, handles Dependency Injection registration, CORS configurations, and Hangfire background queues.

#### Frontend Directory (`/FrontEnd`)
*   [src/app/services](file:///e:/Grad/FinSight/FrontEnd/src/app/services): Manages API calls. Contains [auth.service.ts](file:///e:/Grad/FinSight/FrontEnd/src/app/services/auth.service.ts) (storing tokens) and [alert.service.ts](file:///e:/Grad/FinSight/FrontEnd/src/app/services/alert.service.ts) (managing alerts).
*   [src/app/components](file:///e:/Grad/FinSight/FrontEnd/src/app/components): Houses modular UI layouts (Dashboard, Login/Register forms, Sidebar, Header, and CashFlowChart).
*   [src/app/Pages](file:///e:/Grad/FinSight/FrontEnd/src/app/Pages): Contains page-specific assemblies like `alerts-page`.
*   [proxy.conf.json](file:///e:/Grad/FinSight/FrontEnd/proxy.conf.json): Angular proxy configurations to map client `/api` to the backend SSL port (`https://localhost:7124`) to bypass CORS blocks during local debugging.

#### Python Scripts Directory (`/agent py scripts`)
*   [FinSight_Agent_Prototype.py](file:///e:/Grad/agent%20py%20scripts/FinSight_Agent_Prototype.py): A standalone Python simulation of the RAG pipeline using LangChain and Google's Gemini models.
*   [fix_langflow_json.py](file:///e:/Grad/agent%20py%20scripts/fix_langflow_json.py): Automatically fixes compatibility bugs in the LangFlow JSON workflow structure (imports, tool parameters, prompt values).
*   [generate_report.py](file:///e:/Grad/agent%20py%20scripts/generate_report.py): Script utilized to fetch git commit details and synchronize branch history with Atlassian Jira issue states.

---

## 4. How to Setup and Run the Program Locally

To get the full pipeline working on your development machine, follow these steps in order.

### Step 1: Clone and Configure the Databases
1. Ensure **LocalDB** or SQL Server is running.
2. Open `/BackEnd/BackEnd/appsettings.json`. Under `ConnectionStrings.default`, verify the data source coordinates.
3. Apply migration to build the tables:
   ```powershell
   dotnet ef database update
   ```

### Step 2: Configure External Keys
Provide keys inside `/BackEnd/BackEnd/appsettings.json`:
*   `LangFlow:ApiKey`: LangFlow API authorization key.
*   `ForecastingSettings:ApiKey`: Nixtla TimeGPT authorization token. If left blank, the application will fallback to a simulated model.

> [!NOTE]
> **Forecasting Fallback**: If you do not have a Nixtla TimeGPT API token, the backend client (`NixtlaTimeGptClient.cs`) dynamically intercepts calls and returns a regression simulation based on trend analysis and weekly seasonal sine waves to allow offline testing.

### Step 3: Run LangFlow Orchestrator
1. Open a terminal, cd to the Python environment or create one, and activate it:
   ```powershell
   venv\Scripts\activate
   ```
2. Start the LangFlow instance:
   ```powershell
   python -m langflow run
   ```
3. Open `http://localhost:7860` in your browser.
4. Import `FinSight_Agent_WorkFlow.json`. Obtain the workflow ID and update `LangFlow:WebhookUrl` inside the C# `appsettings.json` file.

### Step 4: Run the Backend API
1. Start the API using Visual Studio/Rider, or execute:
   ```powershell
   dotnet run
   ```
2. The application will boot up at `https://localhost:7124` (Swagger: `https://localhost:7124/swagger/index.html`).
3. Hangfire dashboard will run at `https://localhost:7124/hangfire`.

### Step 5: Start the Angular UI
1. Navigate to the `/FrontEnd` directory.
2. Install npm dependencies:
   ```bash
   npm install
   ```
3. Launch the development server:
   ```bash
   npm run start
   ```
4. Access the web interface at `http://localhost:4200`.

### Step 6: Triggering a Test Forecast
Rather than waiting for the nightly cron, you can manually trigger the analysis loop:
1. Open `https://localhost:7124/hangfire`.
2. Navigate to **Recurring Jobs**.
3. Select `nightly-forecasting-job` and click **Trigger now**.
4. Monitor the C# terminal and LangFlow console. Fresh alerts will be written into your DB and rendered dynamically on the Angular dashboard!

---

## 5. Architectural Critiques & Refinements Required

As a junior developer, you should pay close attention to code quality and design patterns. The codebase has a few design issues that violate best practices. We must address these before deployment:

### 5.1. Direct Injection of DbContext (Violation of SRP & DIP)
*   **The Issue**: `TransactionsController`, `AlertsController`, and `ContextController` all inject `FinSightContext` directly into their constructors and execute SQL queries using EF Core directly (e.g., `_context.Transactions.Where(...)`).
*   **Why it's bad**: This violates the **Single Responsibility Principle (SRP)** and **Dependency Inversion Principle (DIP)**. Controllers should only be responsible for handling requests and return payloads; data access details should be hidden.
*   **The Solution**: We need to migrate all controllers to use the newly implemented repository layer via `IUnitOfWork`. Instead of `_context.Alerts.AddAsync(alert)`, the code should run `_unitOfWork.Alerts.AddDangerAlertAsync(...)`.

### 5.2. Hardcoded Frontend API URL (Violation of Decoupling)
*   **The Issue**: In `alert.service.ts`, the endpoint URL is hardcoded as:
    `private readonly apiUrl = 'https://localhost:7124/api/alerts';`
*   **Why it's bad**: If the API ports change or the application is deployed to production, this service will continue pointing to localhost, breaking the UI.
*   **The Solution**: Change this to use `environment.apiUrl` (just like `AuthService` and `ForecastService` do), allowing the Angular proxy configuration to handle routing seamlessly.

> [!WARNING]
> **Hardcoded API URLs in Production**: Any hardcoded IP addresses or local URLs in the client service layer will cause network failures once deployed. All endpoints must inherit from the base environment settings.

### 5.3. Lack of Global Exception Handling
*   **The Issue**: Every controller action wraps code in try-catch blocks and manually returns `StatusCode(500, ex.Message)`.
*   **Why it's bad**: This results in duplicated code, boilerplates, and risks leaking database stack traces to the public frontend.
*   **The Solution**: Implement a global Exception Handling Middleware in ASP.NET Core. This catches all unhandled errors, logs them using structured logging, and returns a sanitized JSON message (`ApiResponse<object>`).

### 5.4. Missing API Response Standardization
*   **The Issue**: Some endpoints return raw arrays, others return anonymous objects (e.g., `{ message, count }`), and others return DTOs.
*   **Why it's bad**: It makes consumption on the frontend complex and unpredictable.
*   **The Solution**: Implement a unified standard envelope class:
    ```csharp
    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public T Data { get; set; }
        public List<string> Errors { get; set; }
    }
    ```

### 5.5. Clean Startup Class
*   **The Issue**: `Program.cs` is becoming cluttered with dozens of service registrations, Hangfire options, and CORS configurations.
*   **Why it's bad**: As the project grows, it becomes harder to read and prone to merge conflicts.
*   **The Solution**: Refactor registrations into extension methods:
    `builder.Services.AddRepositoryLayer();`
    `builder.Services.AddExternalClients();`
    This keeps the startup pipeline clean.
