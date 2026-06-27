# Pull Request Documentation: AI CFO Orchestration and Forecasting Engine

## 1. Overview
This pull request introduces the core Artificial Intelligence and Forecasting infrastructure for the FinSight platform. It transitions the application from a standard CRUD backend into an event-driven, agentic architecture capable of asynchronous financial analysis and real-time alerting.

The integration successfully connects the C# .NET Core Backend with the Nixtla TimeGPT API for predictive analytics, and a local LangFlow microservice powered by Groq (Llama 3) for autonomous CFO analysis.

## 2. Architectural Additions

### 2.1. Agentic RAG Context Endpoints
A dedicated set of read-only endpoints was created specifically to serve as tools for the LangFlow AI Agent. These allow the agent to fetch real-time financial context autonomously during its thought process.
- **Controller:** `ContextController.cs`
- **Endpoints:**
  - `GET /api/context/company/{companyId}/summary`
  - `GET /api/context/company/{companyId}/expenses/top`
  - `GET /api/context/company/{companyId}/forecasts/latest`

### 2.2. Webhook Integration for AI Alerts
A secure webhook controller was introduced to allow the autonomous LangFlow agent to communicate back to the C# Backend and persist its findings directly into the SQL database.
- **Controller:** `AgentWebhookController.cs`
- **Endpoints:**
  - `POST /api/webhooks/langflow/cfo-alerts`

### 2.3. Asynchronous Forecasting Background Job
A recurring background service was implemented using Hangfire. This job acts as the catalyst for the entire pipeline, automating data aggregation, external API communication, and the triggering of the AI agent.
- **Service:** `ForecastingJob.cs`
- **Features:** 
  - Aggregates recent invoice and transaction volumes.
  - Interfaces with the `NixtlaTimeGptClient` to generate 90-day predictive cash flows.
  - Dynamically calculates the `RiskLevel` based on safety thresholds.

### 2.4. Orchestration Client
A dedicated HTTP client was created to trigger the local LangFlow pipeline immediately following a successful forecast generation.
- **Service:** `LangFlowOrchestratorClient.cs`
- **Features:** Submits a structured JSON payload to the LangFlow REST API mimicking a user-initiated analysis request.

## 3. System Workflows

### 3.1. Orchestration Sequence Diagram
The following sequence diagram illustrates the automated, two-way communication loop between the C# Backend, the TimeGPT predictive model, and the LangFlow analytical agent.

```mermaid
sequenceDiagram
    participant Hangfire as Hangfire Background Job
    participant TimeGPT as Nixtla TimeGPT API
    participant Backend as C# REST API
    participant LangFlow as LangFlow Orchestrator (Llama 3)
    participant DB as SQL Server Database

    Hangfire->>Backend: Trigger ForecastingJob
    Backend->>DB: Aggregate Invoice Data
    Backend->>TimeGPT: Request 90-day Cash Flow Forecast
    TimeGPT-->>Backend: Return Forecast Data
    Backend->>DB: Persist Forecast Record
    Backend->>LangFlow: POST /api/v1/run (Trigger Analysis)
    
    note right of LangFlow: Agentic RAG & Analysis Loop
    LangFlow->>Backend: GET /api/context/... (Fetch Context via Custom Tools)
    Backend-->>LangFlow: Return Financial Context
    LangFlow->>LangFlow: Analyze Forecast against Safety Thresholds
    opt If Forecast < Threshold
        LangFlow->>Backend: POST /api/webhooks/langflow/cfo-alerts (Webhook Tool)
        Backend->>DB: Persist CFO Alert
    end
```

### 3.2. Class Architecture Diagram
The relationships between the newly introduced components are detailed below.

```mermaid
classDiagram
    class ForecastingJob {
        +ExecuteAsync() Task
    }
    class NixtlaTimeGptClient {
        +GetForecastAsync() Task
    }
    class LangFlowOrchestratorClient {
        +TriggerCfoAnalysisAsync(forecastId, companyId, cash30, cash60, cash90, riskLevel) Task
    }
    class ContextController {
        +GetCompanySummary(companyId) IActionResult
        +GetTopExpenses(companyId) IActionResult
        +GetLatestForecasts(companyId) IActionResult
    }
    class AgentWebhookController {
        +ReceiveCfoAlert(alertDto) IActionResult
    }

    ForecastingJob --> NixtlaTimeGptClient : consumes
    ForecastingJob --> LangFlowOrchestratorClient : consumes
    LangFlowOrchestratorClient ..> ContextController : indirect (via LangFlow HTTP)
    LangFlowOrchestratorClient ..> AgentWebhookController : indirect (via LangFlow HTTP)
```

## 4. Configuration Changes
- `appsettings.json`: Added `LangFlow` and `ForecastingSettings` sections containing API keys and the base URLs for the local LangFlow instance and the external TimeGPT service.
- `Program.cs`: Registered Hangfire services, enabled the Hangfire Dashboard, and injected the newly created interfaces (`ILangFlowOrchestratorClient`, `IForecastingService`) into the DI container.

## 5. Testing Notes
- **Testing Guide:** A `TESTING_GUIDE.md` file was added to the repository root. It provides step-by-step instructions for team members to run LangFlow locally and manually trigger the `ForecastingJob` via the Hangfire Dashboard for validation.
- **Data Seeding:** The `DatabaseSeeder.cs` was updated to ensure dummy company data and invoices exist prior to pipeline execution.
