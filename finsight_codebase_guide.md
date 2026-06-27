# FinSight Codebase Guide: Developer Onboarding & Architecture Report

The FinSight platform is an AI-powered Virtual CFO application designed for Small and Medium Enterprises (SMEs). This document provides an onboarding guide and architectural breakdown. It delineates the codebase structure, module relationships, local installation procedures, and required architectural refinements.

---

## 1. High-Level Overview & Tech Stack

FinSight aggregates historical financial transactions, generates cash flow forecasts, and employs agentic workflows to alert business owners of financial risks in natural language.

### Technology Stack
*   **Frontend**: Angular SPA (version 19) utilizing TailwindCSS, Chart.js (`ng2-charts`), and Reactive Forms.
*   **Backend**: ASP.NET Core Web API (C# version 10.0).
*   **Database**: SQL Server LocalDB, accessed via Entity Framework Core (EF Core).
*   **Forecasting Engine**: Nixtla TimeGPT (accessed via REST API v2) for time-series cash flow forecasting.
*   **Orchestration / Intelligence Agent**: LangFlow, managing custom tool calling and execution with Groq-hosted Llama 3 models.
*   **Scheduling**: Hangfire, utilized to schedule and trigger daily forecasting runs.

---

## 2. Architecture & Relational Diagrams

The interaction of the system's components is represented by the following system architecture, database schema, data orchestration flow, and C# class hierarchy diagrams.

### 2.1. System Architecture Diagram
The diagram below illustrates the interactions between the Angular client, ASP.NET Core backend, and external microservices. The Frontend communicates with the Backend via a proxy, while the Backend coordinates with the Database, TimeGPT, and the LangFlow Agent.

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
The database schema maps financial historical data, daily aggregations, predictive forecasts, system security, and AI-generated insights.

```mermaid
erDiagram
    COMPANY ||--o{ APPLICATION_USER : "has"
    COMPANY ||--o{ TRANSACTION : "records"
    COMPANY ||--o{ INVOICE_BILL : "tracks"
    COMPANY ||--o{ FORECAST : "receives"
    COMPANY ||--o{ ALERT : "triggers"
    COMPANY ||--o{ CHAT_HISTORY : "retains"
    COMPANY ||--o{ DAILY_AGGREGATED_TRANSACTION : "aggregates"

    APPLICATION_USER ||--o{ CHAT_HISTORY : "asks"
    FORECAST ||--o{ FORECAST_DATA_POINT : "contains"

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

    DAILY_AGGREGATED_TRANSACTION {
        int Id PK
        int CompanyId FK
        DateTime Date
        decimal NetCashFlow
        decimal TotalRevenue
        decimal TotalExpense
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

    FORECAST_DATA_POINT {
        int ForecastDataPointId PK
        int ForecastId FK
        DateTime Date
        decimal Value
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
The analytical pipeline executes in a closed loop. The backend initiates the analysis and triggers the AI Agent. The AI Agent subsequently queries the backend for data before executing a webhook to save the generated alerts.

```mermaid
sequenceDiagram
    autonumber
    participant Scheduler as Hangfire Scheduler
    participant Backend as C# ASP.NET Backend
    participant TimeGPT as Nixtla TimeGPT API v2
    participant DB as SQL Server
    participant Agent as LangFlow CFO Agent (Llama 3)

    Scheduler->>Backend: Trigger ForecastingJob(CompanyId)
    Backend->>DB: Fetch daily aggregated transactions for CompanyId
    Backend->>TimeGPT: POST /v2/forecast (historical daily cash balances)
    TimeGPT-->>Backend: Return predicted values array (mean)
    Backend->>DB: Save Forecast & ForecastDataPoints (Status: "Pending AI Explanation...")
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
> **The Webhook Security Layer**: The webhook controller (`POST /api/webhooks/langflow/cfo-alerts`) lacks authentication. A production deployment requires a shared secret or a JWT signature verification scheme to prevent unauthorized clients from writing fake financial alerts.

### 2.4. Backend Class Diagram
This class diagram depicts the dependency injection structure utilized in the backend data access layer.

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
        +ExecuteAsync(companyId: int?): Task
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

The local code contains three main modules: the **Backend API**, the **Angular Frontend**, and the **Python LangFlow Integration Scripts**.

### 3.1. Local & Remote Branch Mapping
The repository features remote-tracking branches representing active features:

1.  **`main`**: The stable branch containing the initial JWT authentication setup and basic entity models.
2.  **`feature/KAN-172-KAN-175-KAN-177-unit-of-work`**: Implements the Repository and Unit of Work patterns for database operations.
3.  **`feature/jira-tasks-implementation`**: Introduces CSV parsing abstractions, `BankStatementCsvParser`, and the `CashFlowAggregationService`.
4.  **`feature/KAN-16-KAN-17-frontend`**: Bootstraps the Angular frontend (login forms, routing guards, authentication interceptors).
5.  **`feature/Alerts`**: Incorporates frontend layout modifications, CSV parsing logic, and alerting endpoints.
6.  **`feature/langflow-cfo-integration`**: Implements the orchestrator communication layer, `DatabaseSeeder`, and the Python workspace.
7.  **`feature/nixtla-v2-and-optimizations`** (Active Development): Contains V2 Nixtla integration, transaction aggregation, UI dataset viewer enhancements, and session-scoped execution.

---

### 3.2. Code Module Directory Structures

#### Backend Directory (`/BackEnd/BackEnd`)
*   [Models](file:///E:/Grad/FinSight/BackEnd/BackEnd/Models): Defines database entities. Contains [Enums.cs](file:///E:/Grad/FinSight/BackEnd/BackEnd/Models/Enums.cs) for custom types (`AlertType`, `AlertSeverity`, `CostBehavior`). Holds the newly added [DailyAggregatedTransaction.cs](file:///E:/Grad/FinSight/BackEnd/BackEnd/Models/DailyAggregatedTransaction.cs) and [ForecastDataPoint.cs](file:///E:/Grad/FinSight/BackEnd/BackEnd/Models/ForecastDataPoint.cs).
*   [Context](file:///E:/Grad/FinSight/BackEnd/BackEnd/Context): Houses the EF Core [FinSightContext.cs](file:///E:/Grad/FinSight/BackEnd/BackEnd/Context/FinSightContext.cs), configuring relationships, indices, and constraints.
*   [Repositories](file:///E:/Grad/FinSight/BackEnd/BackEnd/Repositories): Implements Unit of Work and Repositories to decouple database transactions from business services.
*   [Services](file:///E:/Grad/FinSight/BackEnd/BackEnd/Services): Implements core business logic. Holds [ForecastingJob.cs](file:///E:/Grad/FinSight/BackEnd/BackEnd/Services/ForecastingJob.cs) (forecast calculations) and [TransactionCategorizer.cs](file:///E:/Grad/FinSight/BackEnd/BackEnd/Services/TransactionCategorizer.cs) (fixed vs. variable classification).
*   [Controllers](file:///E:/Grad/FinSight/BackEnd/BackEnd/Controllers): Handles Web API routing.
    *   [ContextController.cs](file:///E:/Grad/FinSight/BackEnd/BackEnd/Controllers/ContextController.cs): Exposes read-only details for the LangFlow Agent.
    *   [AlertsController.cs](file:///E:/Grad/FinSight/BackEnd/BackEnd/Controllers/AlertsController.cs): Manages alerts and contains the test seeding endpoint.
    *   [DatasetController.cs](file:///E:/Grad/FinSight/BackEnd/BackEnd/Controllers/DatasetController.cs): Manages aggregation, compression, and day-simulation actions.
*   [Infrastructure/Forecasting](file:///E:/Grad/FinSight/BackEnd/BackEnd/Infrastructure/Forecasting): Houses [NixtlaTimeGptClient.cs](file:///E:/Grad/FinSight/BackEnd/BackEnd/Infrastructure/Forecasting/NixtlaTimeGptClient.cs). It accesses `/v2/forecast`. When keys are inactive or absent, it falls back to a local regression simulation.
*   [Program.cs](file:///E:/Grad/FinSight/BackEnd/BackEnd/Program.cs): Configures dependency injection, authorization middleware, Hangfire task runners, and application startup routines.

#### Frontend Directory (`/FrontEnd`)
*   [src/app/services](file:///E:/Grad/FinSight/FrontEnd/src/app/services): Manages API communication. Contains [auth.service.ts](file:///E:/Grad/FinSight/FrontEnd/src/app/services/auth.service.ts), [dataset.service.ts](file:///E:/Grad/FinSight/FrontEnd/src/app/services/dataset.service.ts), and [forecast.service.ts](file:///E:/Grad/FinSight/FrontEnd/src/app/services/forecast.service.ts).
*   [src/app/components](file:///E:/Grad/FinSight/FrontEnd/src/app/components): Houses modular UI layouts (Dashboard, Login/Register forms, Sidebar, Header, DatasetViewer, and CashFlowChart).
*   [proxy.conf.json](file:///E:/Grad/FinSight/FrontEnd/proxy.conf.json): Configures the dev-server proxy to route frontend `/api` requests to backend SSL port `7124` to bypass local CORS restrictions.

#### Python Scripts Directory (`/agent py scripts`)
*   [FinSight_Agent_Prototype.py](file:///E:/Grad/agent%20py%20scripts/FinSight_Agent_Prototype.py): Standalone prototype of the RAG pipeline using LangChain.
*   [fix_langflow_json.py](file:///E:/Grad/agent%20py%20scripts/fix_langflow_json.py): Resolves compatibility properties inside the LangFlow JSON workflow structure.
*   [generate_report.py](file:///E:/Grad/agent%20py%20scripts/generate_report.py): Synchronizes commit logs with Atlassian Jira issue states.

---

## 4. How to Setup and Run the Program Locally

Execute the following setup steps in order to spin up the local development environment:

### Step 1: Initialize the Databases
1. Ensure the **SQL Server LocalDB** instance named `(localdb)\MSSQLLocalDB` is running.
2. Verify the configuration settings in `/BackEnd/BackEnd/appsettings.json` under `ConnectionStrings:default`.
3. Apply migration to construct the local database schema:
   ```powershell
   dotnet ef database update
   ```

### Step 2: Configure Secret Keys
Provide active API authorization keys in `/BackEnd/BackEnd/appsettings.json`:
*   `LangFlow:ApiKey`: LangFlow API authorization key.
*   `ForecastingSettings:ApiKey`: Nixtla TimeGPT authorization token. 

> [!NOTE]
> **API Key Failsafe**: If the Nixtla API token is invalid, the backend client (`NixtlaTimeGptClient.cs`) logs a warning and falls back to a mathematical regression simulation to permit local offline testing.

### Step 3: Run the LangFlow Instance
1. Open a console window, navigate to the Python environment directory, and activate it:
   ```powershell
   venv\Scripts\activate
   ```
2. Launch the LangFlow orchestrator:
   ```powershell
   python -m langflow run
   ```
3. Open `http://localhost:7860` in the browser.
4. Import `FinSight_Agent_WorkFlow.json`. Copy the output flow ID and set the `LangFlow:WebhookUrl` parameter inside the C# `appsettings.json` file.

### Step 4: Run the ASP.NET Core API
1. Run the API from the command line:
   ```powershell
   dotnet run --launch-profile "https"
   ```
2. The endpoint will be available at `https://localhost:7124`. The Swagger UI is situated at `https://localhost:7124/swagger/index.html`.
3. The Hangfire scheduler dashboard operates at `https://localhost:7124/hangfire`.

### Step 5: Start the Angular Web App
1. Open a terminal and navigate to the `/FrontEnd` directory.
2. Install the necessary node packages:
   ```bash
   npm install
   ```
3. Boot the local server:
   ```bash
   npm run start
   ```
4. Open your browser and navigate to `http://localhost:4200` to interact with the UI.

### Step 6: Populate Test Alerts
To seed testing alerts across all companies in the local database:
Make a HTTP POST request to the anonymous seed endpoint:
```powershell
Invoke-RestMethod -Method Post -Uri "https://localhost:7124/api/alerts/seed" -SkipCertificateCheck
```

---

## 5. Architectural Critiques & Refinements Required

The codebase contains design patterns and code styles that violate software engineering principles. The following areas require adjustments before production deployment:

### 5.1. Direct Injection of DbContext (Violation of SRP & DIP)
*   **The Issue**: Several controllers (e.g., `TransactionsController`, `AlertsController`) inject `FinSightContext` directly and query tables.
*   **Why it violates principles**: This practice violates the **Single Responsibility Principle (SRP)** and the **Dependency Inversion Principle (DIP)**. Controllers should delegate data queries to abstraction layers.
*   **The Solution**: Refactor all data querying logic to utilize the repository abstractions exposed by `IUnitOfWork`.

### 5.2. Hardcoded Frontend API URL (Violation of Decoupling)
*   **The Issue**: `alert.service.ts` hardcodes its target location:
    `private readonly apiUrl = 'https://localhost:7124/api/alerts';`
*   **Why it violates principles**: If the API hosting port changes or when the frontend is compiled for production environments, calls will fail.
*   **The Solution**: Bind the service URL to the `environment.apiUrl` property to allow Angular's proxy mechanism to resolve targets dynamically.

### 5.3. Lack of Global Exception Handling
*   **The Issue**: Methods within controllers contain repeating try-catch blocks returning `StatusCode(500, ex.Message)`.
*   **Why it violates principles**: This generates code redundancy and exposes technical server stack traces to users.
*   **The Solution**: Register an Exception Handling Middleware in the ASP.NET Core pipeline to log exceptions and return standardized error objects.

### 5.4. Missing API Response Standardization
*   **The Issue**: Endpoints return raw arrays, anonymous objects, or specific model structures inconsistently.
*   **Why it violates principles**: This makes consumption in frontend services unpredictable and prone to compilation warnings.
*   **The Solution**: Envelop all API results in a generic `ApiResponse<T>` wrapper:
    ```csharp
    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public T Data { get; set; }
        public List<string> Errors { get; set; }
    }
    ```

### 5.5. Startup Configuration Organization
*   **The Issue**: `Program.cs` contains a large block of service registrations, Hangfire, and CORS configurations.
*   **Why it violates principles**: Large registration scripts complicate code reviews and increase the risk of git merge conflicts.
*   **The Solution**: Move service bindings into separate extension files (e.g., `builder.Services.AddDataAccessServices();`).
