# FinSight's Application UML Diagrams

The following document outlines the system's architecture, the application's domain models, and the platform's core behavioral flows. The diagrams are extensively drawn to provide a comprehensive understanding of the suite's capabilities.

## 1. The System's Architecture (Component Diagram)

This diagram illustrates the application's core structural components and the network's communication pathways.

```mermaid
graph TD
    %% Frontend Layer
    subgraph Frontend [The Frontend's Layer]
        UI[Angular SPA\nUser's Dashboard]
    end

    %% Backend Layer
    subgraph Backend [The Backend's Layer]
        API[.NET Core Web API\nThe System's Core]
        EF[Entity Framework Core\nThe ORM's Context]
        Auth[ASP.NET Identity\nThe User's Security]
    end

    %% AI Layer
    subgraph AI [The AI's Orchestration Layer]
        Langflow[Langflow Server\nThe Agent's Orchestrator]
        Groq[Groq API\nThe LLM's Engine]
    end

    %% Database Layer
    subgraph DB [The Database's Layer]
        SQL[(SQL Server\nThe Data's Storage)]
    end

    %% External APIs
    subgraph External [The External's APIs]
        Nixtla[Nixtla TimeGPT\nThe Forecasting's Engine]
    end

    %% Connections
    UI -- "HTTPS Requests" --> API
    API -- "LINQ Queries" --> EF
    API -- "Authentication" --> Auth
    EF -- "SQL Queries" --> SQL
    Auth -- "Identity Queries" --> SQL
    
    API -- "Context-Injected Prompts" --> Langflow
    Langflow -- "LLM Invocations" --> Groq
    Langflow -- "Scenario Webhooks" --> API
    API -- "Time-Series Data" --> Nixtla
```

### The Architecture's Explanation
The application's architecture follows a classic three-tier design, heavily augmented by an external AI orchestration layer. 
* **The Frontend's Role:** The Angular application serves as the user's interface, handling the presentation's logic. 
* **The Backend's Role:** The `.NET Core` API acts as the system's brain, securing the user's identity and validating the data's integrity. It uses the `Entity Framework's` context to seamlessly map C# objects to the SQL Server's tables.
* **The AI's Role:** Langflow sits parallel to the backend, acting as the system's reasoning engine. The backend pushes the database's context to Langflow, which processes the user's queries using Groq's LLM capabilities.

---

## 2. The Domain's Models (Class Diagram)

This diagram maps out the database's schema and the models' relationships using the application's `Entity Framework` entities.

```mermaid
classDiagram
    class Company {
        +int CompanyId
        +string Name
        +decimal CashBalance
        +decimal CashThreshold
    }
    
    class ApplicationUser {
        +string Id
        +int? CompanyId
        +string FullName
    }
    
    class Alert {
        +int AlertId
        +int CompanyId
        +AlertType Severity
        +string Message
        +bool IsRead
    }
    
    class Forecast {
        +int ForecastId
        +int CompanyId
        +decimal Cash30Days
        +decimal Cash60Days
        +decimal Cash90Days
        +RiskLevel RiskLevel
    }
    
    class Scenario {
        +int Id
        +string Name
        +ScenarioType ScenarioType
        +ScenarioStatus Status
    }
    
    class ScenarioEvent {
        +int Id
        +int ScenarioId
        +ScenarioEventType EventType
        +decimal? OneTimeAmount
        +decimal? RecurringAmount
    }
    
    class ScenarioResult {
        +int Id
        +int ScenarioId
        +string AIExplanation
    }

    Company "1" *-- "many" ApplicationUser : "The Company's Users"
    Company "1" *-- "many" Alert : "The Company's Alerts"
    Company "1" *-- "many" Forecast : "The Company's Forecasts"
    Company "1" *-- "many" Scenario : "The Company's Scenarios"
    Scenario "1" *-- "many" ScenarioEvent : "The Scenario's Events"
    Scenario "1" *-- "1" ScenarioResult : "The Scenario's Result"
```

### The Diagram's Explanation
The `Company` entity serves as the application's root aggregate. 
* **The ApplicationUser's Identity:** The user's account is intrinsically tied to the company's ID, establishing a multi-tenant boundary.
* **The Scenario's Anatomy:** A `Scenario` holds the user's hypothetical decisions. It possesses multiple `ScenarioEvent`s (e.g., hiring an employee, receiving an investment). Once simulated, the orchestration layer produces the `ScenarioResult`, representing the AI's analytical conclusion.

---

## 3. The RAG Chat's Flow (Sequence Diagram)

This diagram visualizes the data's journey when the user asks the virtual CFO a question via the chat widget.

```mermaid
sequenceDiagram
    participant User as The User's Client
    participant API as The System's API
    participant DB as The Database's Store
    participant LF as The Langflow's Agent
    participant LLM as The Groq's Model

    User->>API: 1. Asks "What should I do with my runway?"
    activate API
    API->>DB: 2. Requests the Company's Context & Active Alerts
    activate DB
    DB-->>API: 3. Returns the Context's Data
    deactivate DB
    
    Note over API: The API constructs the Enriched Prompt,<br>combining the user's question with the<br>database's context.

    API->>LF: 4. Pushes the Enriched Prompt
    activate LF
    LF->>LLM: 5. Forwards the Prompt's Content
    activate LLM
    LLM-->>LF: 6. Returns the AI's Response
    deactivate LLM
    LF-->>API: 7. Returns the Agent's Output
    deactivate LF
    
    API->>DB: 8. Saves the Chat's History
    API-->>User: 9. Displays the CFO's Answer
    deactivate API
```

### The Sequence's Explanation
This sequence highlights the application's **"Push Method"** architecture. Instead of the AI's agent autonomously querying the database's restricted endpoints, the `.NET Core` API securely fetches the user's context directly. It formats the data's summary and injects it into the prompt's payload, ensuring the LLM's response is both secure and highly contextualized.

---

## 4. The Scenario Simulator's Flow (Sequence Diagram)

This diagram maps out the asynchronous process of testing hypothetical financial decisions.

```mermaid
sequenceDiagram
    participant User as The User's Client
    participant API as The System's API
    participant Nixtla as The Nixtla's Engine
    participant LF as The Langflow's Agent
    participant DB as The Database's Store

    User->>API: 1. Submits the Scenario's Events
    activate API
    API->>Nixtla: 2. Requests the Time-Series Forecast
    activate Nixtla
    Nixtla-->>API: 3. Returns the Forecast's Curve
    deactivate Nixtla
    
    API->>DB: 4. Saves the Scenario's Forecast
    
    API--)LF: 5. Triggers the Analysis Webhook (Async)
    API-->>User: 6. Acknowledges the Simulation's Start
    deactivate API
    
    Note over LF, DB: The Langflow's Agent begins background processing
    
    activate LF
    LF->>API: 7. Requests the Scenario's Summary Context
    API-->>LF: 8. Returns the Context's Details
    
    LF->>API: 9. Requests the Forecast's Curve Data
    API-->>LF: 10. Returns the Forecast's Points
    
    LF->>LF: 11. Analyzes the Data's Implications
    
    LF->>API: 12. PUSHES the Scenario's Result (Alerts + Explanation)
    activate API
    API->>DB: 13. Saves the Result's Entities
    API-->>LF: 14. Acknowledges the Result's Receipt
    deactivate API
    deactivate LF
```

### The Simulation's Explanation
The scenario simulator relies heavily on the system's asynchronous orchestration. Because the LLM's analysis takes a considerable amount of time, the backend immediately frees the user's thread after saving the base forecast. The Langflow's agent independently fetches the required data using the system's internal `ScenarioAgentToolsController`, performs its reasoning, and explicitly pushes the final results back to the database via a dedicated webhook.

---

## 5. The System's Capabilities (Use Case Diagram)

This diagram outlines the application's high-level functionalities from the perspective of the business owner.

```mermaid
flowchart LR
    %% Define the Actor
    CFO((The Company's CFO))

    %% Define the System Boundary
    subgraph FinSight [The FinSight's Platform]
        direction TB
        UC1([View the Dashboard's Analytics])
        UC2([Read the System's Alerts])
        UC3([Chat with the AI's Assistant])
        UC4([Simulate the Business's Scenarios])
        UC5([Upload the Bank's Statements])
    end

    %% Actor to Use Case Associations (Standard UML uses lines without arrows)
    CFO --- UC1
    CFO --- UC2
    CFO --- UC3
    CFO --- UC4
    CFO --- UC5
    
    %% Internal Use Case Dependencies (Dashed arrows)
    UC4 -. "Updates the Analytics" .-> UC1
    UC3 -. "References the Alerts" .-> UC2
```

### The Use Case's Explanation
The CFO interacts with the platform's features to maintain the company's financial health. The user's primary action is viewing the dashboard's metrics. However, the system's true power lies in the interconnected nature of the features: the AI's assistant seamlessly references the system's active alerts, and the business's simulated scenarios directly influence the dashboard's projected runway curves.

---

## 6. The User's Flow (State Diagram)

This diagram meticulously maps the user's navigational states across the entire application's interface, leaving nothing out.

```mermaid
stateDiagram-v2
    [*] --> Login : The User's Arrival
    
    state "The Public's Space" as Public {
        Login --> Register : "Clicks Sign Up"
        Register --> Login : "Successful Registration"
    }
    
    Login --> Dashboard : "Successful Authentication"
    
    state "The Application's Core (Protected)" as App {
        Dashboard --> Alerts : "Navigates to Alerts"
        Dashboard --> Upload : "Navigates to Upload"
        Dashboard --> DatasetViewer : "Navigates to Dataset"
        
        state "The Simulator's Hub" as Scenarios {
            ScenarioList --> ScenarioBuilder : "Creates New Scenario"
            ScenarioBuilder --> ScenarioList : "Saves as Draft"
            ScenarioBuilder --> ScenarioResults : "Executes Simulation"
            ScenarioResults --> InvestorComparison : "Analyzes the Options"
            InvestorComparison --> ScenarioList : "Returns to Hub"
            ScenarioList --> ScenarioResults : "Reviews Past Result"
        }
        
        Dashboard --> ScenarioList : "Navigates to Simulator"
        
        Alerts --> Dashboard : "Returns to Dashboard"
        Upload --> DatasetViewer : "Successful Upload"
        DatasetViewer --> Dashboard : "Returns to Dashboard"
        
        %% Global Floating Widget
        state "The AI's Floating Widget" as Chat {
            Idle --> Active : "Opens Chat Overlay"
            Active --> Idle : "Closes Chat Overlay"
        }
    }
    
    App --> Login : "The User's Logout"
```

### The Flow's Explanation
The user's journey begins in the public's domain, requiring strict authentication before entering the application's core. Once inside, the `Dashboard` serves as the user's central hub. From there, the user can navigate to discrete operational spaces (Alerts, Upload, Dataset). 
The `Scenario Simulator` represents the system's most complex nested flow, guiding the user from creation to simulation, and ultimately to analytical comparison. Additionally, the AI's Chat Widget operates as an omnipresent overlay, accessible from any state within the application's core.
