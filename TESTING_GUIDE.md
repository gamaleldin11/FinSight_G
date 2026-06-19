# FinSight AI Orchestration Guide

This guide explains how the FinSight C# Backend communicates with the Python LangFlow Agent, and how to test the full pipeline locally.

## 🧠 How it Works (The Orchestration Loop)

The architecture is a completely automated, two-way communication loop:

1. **The Trigger**: A recurring background job (Hangfire) runs in the C# Backend. It gathers recent invoices and calls the TimeGPT API to generate 90-day cash flow forecasts.
2. **Calling LangFlow**: Once the forecast is saved to the SQL database, the C# Backend fires an HTTP POST request to your LangFlow API (`http://127.0.0.1:7860`). It sends a payload that acts exactly like a user typing a chat message: *"Analyze the financial health for Company X using Forecast ID Y."*
3. **The Agent Runs**: LangFlow receives the prompt, spins up the Llama 3 LLM (via Groq), and autonomously uses its Custom Tools to call *back* into the C# API to fetch the financial context and forecast data.
4. **The Verdict**: The Agent analyzes the data against the safety thresholds. If the company is in danger, it formats a JSON alert and fires its Webhook Tool to send the alert payload directly to the C# SQL Database!

---

## 🚦 Does LangFlow need to be active?

**YES.** LangFlow is acting as an active microservice. If LangFlow is closed, the C# Backend's HTTP request will fail with a `Connection Refused` error. 

For the pipeline to work, **both** the C# Backend and LangFlow must be running simultaneously on your machine.

---

## 🧪 How to Test It Right Now

You can test the entire pipeline locally right now by simulating the background job!

### Step 1: Start LangFlow
1. Open a terminal and activate your virtual environment.
2. Run `python -m langflow run`
3. Ensure your FinSight flow is open and active on `http://127.0.0.1:7860`.

### Step 2: Start the C# Backend
1. Open the `BackEnd.sln` solution in Visual Studio or Rider.
2. Hit **Run** (or `dotnet run` in the terminal) to start the API on `https://localhost:7196`.

### Step 3: Trigger the Pipeline
We don't need to wait for the automatic background job. We can manually trigger it using the Hangfire Dashboard!
1. Open your browser to the C# Hangfire Dashboard (`https://localhost:7124/hangfire`).
2. Click on the **Recurring Jobs** tab at the top.
3. Select the `ForecastingJob` checkbox and click the **Trigger now** button.

### Step 4: Watch the Magic!
* **In the C# Console**: You will see it generate the forecast, and then log: `"Successfully triggered LangFlow orchestration for Forecast..."`
* **In the LangFlow Terminal**: You will see the agent wake up, execute its thought process, and trigger its tools.
* **In your SQL Database**: Refresh your `Alerts` table. You will see a brand new warning generated purely by the AI!
