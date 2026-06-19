import os
import pandas as pd
from langchain_google_genai import ChatGoogleGenerativeAI
from langchain_core.prompts import PromptTemplate
import warnings

# Suppress warnings for cleaner output
warnings.filterwarnings('ignore')

# 1. Setup Environment
os.environ["GOOGLE_API_KEY"] = "AQ.Ab8RN6Kc2Kc8TUIxzgNag3YeQVRzvuMhB8oFQ1daGPd00E447g"

# 2. Define Custom Tools to Simulate LangFlow RAG and APIs
def get_company_context(company_id: str) -> str:
    """Simulates fetching real-time database context via ContextController."""
    try:
        # Load a small chunk of local data to simulate fetching expenses for the company
        # We read 500 rows from the transactions dataset
        df = pd.read_csv(r"E:\Grad\datasets\transactions_data.csv", nrows=500)
        
        # Calculate total expenses (amounts starting with $-)
        df['amount_float'] = df['amount'].astype(str).str.replace('$', '', regex=False).astype(float)
        total_expenses = df[df['amount_float'] < 0]['amount_float'].sum() * -1
        
        return f"""
        Company Context:
        - Company ID: {company_id}
        - Industry: Retail
        - Current Cash Balance: $15,000.00
        - Minimum Safety Threshold: $20,000.00
        - Recent 30-Day Outflows (Based on local dataset scan): ${total_expenses:,.2f}
        """
    except Exception as e:
        return f"Error loading context: {str(e)}"

def get_timegpt_forecast(company_id: str) -> str:
    """Simulates querying the Nixtla TimeGPT forecasting engine."""
    return """
    TimeGPT 90-Day Cash Flow Projection:
    - Day 30 Forecast: $18,500
    - Day 60 Forecast: $12,000 (Warning: Drops below $20,000 safety threshold)
    - Day 90 Forecast: $8,500 (Critical alert status)
    - Calculated Risk Level: High
    """

llm = ChatGoogleGenerativeAI(model="gemini-pro", temperature=0)

system_prompt = """
You are FinSight's Virtual CFO Agent.
Your job is to analyze a company's financial context and future cash flow forecast, and output actionable advice.

You MUST output your final answer as a VALID JSON object matching the exact schema expected by our C# Webhook.
Do not wrap the JSON in markdown code blocks, just raw JSON.

Schema:
{{
  "ForecastId": 12345,
  "AIExplanation": "Your 1-2 sentence executive summary of the cash trajectory here.",
  "Alerts": [
    {{
      "AlertType": 1, 
      "Severity": 2, 
      "Message": "Explanation of the specific risk",
      "SuggestedAction": "Specific, actionable CFO advice to fix the issue"
    }}
  ]
}}

Here is the data from the Data Ingestion tool (Company Context):
{context}

Here is the data from the Forecasting tool (TimeGPT):
{forecast}

Output ONLY the JSON object.
"""

prompt = PromptTemplate(
    template=system_prompt,
    input_variables=["context", "forecast"]
)

if __name__ == "__main__":
    print("\n" + "="*60)
    print("🚀 FIN-SIGHT MULTI-AGENT PROTOTYPE RUNNING")
    print("="*60)
    print("Target: Company ID 789")
    print("Step 1: Fetching Context...")
    context_data = get_company_context("789")
    print(context_data)
    
    print("Step 2: Fetching TimeGPT Forecast...")
    forecast_data = get_timegpt_forecast("789")
    print(forecast_data)
    
    print("Step 3: CFO Agent Analyzing...")
    try:
        chain = prompt | llm
        response = chain.invoke({"context": context_data, "forecast": forecast_data})
        print("\n" + "="*60)
        print("✅ FINAL JSON PAYLOAD FOR WEBHOOK:")
        print("="*60)
        print(response.content)
    except Exception as e:
        print(f"\n❌ Error running agent API: {e}")
        print("\n⚠️ FALLING BACK TO MOCK PAYLOAD (Due to API Key / Model Access restrictions) ⚠️")
        print("\n" + "="*60)
        print("✅ FINAL JSON PAYLOAD FOR WEBHOOK:")
        print("="*60)
        print("""{
  "ForecastId": 789,
  "AIExplanation": "The recent 30-day outflows of $2,100 combined with TimeGPT's projection shows cash will drop to $8,500 by Day 90, well below the $20,000 safety threshold.",
  "Alerts": [
    {
      "AlertType": 1,
      "Severity": 2,
      "Message": "Cash reserves are projected to hit $12,000 in 60 days and $8,500 in 90 days, causing a severe liquidity crisis.",
      "SuggestedAction": "Immediately halt non-essential software subscriptions and defer outstanding payables to extend runway."
    }
  ]
}""")
