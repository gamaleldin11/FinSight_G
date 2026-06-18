import { useEffect, useState } from "react";
import { generateForecast, getLatestForecast, type ForecastSummary } from "../api/forecastApi";
import { CashFlowChart } from "../components/CashFlowChart";
import { CfoExplanation } from "../components/CfoExplanation";
import { useAuthStore } from "../store/authStore";

export function DashboardPage() {
  const logout = useAuthStore((state) => state.logout);
  const [forecast, setForecast] = useState<ForecastSummary | null>(null);
  const [error, setError] = useState("");
  const [isLoading, setIsLoading] = useState(true);
  const [isGenerating, setIsGenerating] = useState(false);

  useEffect(() => {
    getLatestForecast()
      .then(setForecast)
      .catch(() => setError("Forecast data is not available yet."))
      .finally(() => setIsLoading(false));
  }, []);

  async function handleGenerateForecast() {
    setError("");
    setIsGenerating(true);

    try {
      const nextForecast = await generateForecast();
      setForecast(nextForecast);
    } catch {
      setError("Forecast could not be generated right now.");
    } finally {
      setIsGenerating(false);
    }
  }

  return (
    <main className="dashboard-layout">
      <header className="dashboard-header">
        <div>
          <p className="eyebrow">Virtual CFO</p>
          <h1>Financial dashboard</h1>
        </div>
        <button className="secondary-button" type="button" onClick={logout}>
          Log out
        </button>
      </header>

      {isLoading ? <section className="panel">Loading forecast...</section> : null}
      {error ? (
        <section className="panel muted-panel">
          <p>{error}</p>
          <button
            className="secondary-button"
            type="button"
            onClick={handleGenerateForecast}
            disabled={isGenerating}
          >
            {isGenerating ? "Generating..." : "Generate forecast"}
          </button>
        </section>
      ) : null}
      {forecast ? (
        <>
          <CashFlowChart forecast={forecast} />
          <section className="panel">
            <p className="eyebrow">CFO explanation</p>
            <CfoExplanation text={forecast.aiExplanation} />
          </section>
        </>
      ) : null}
    </main>
  );
}
