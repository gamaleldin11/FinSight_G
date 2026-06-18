import {
  CategoryScale,
  Chart as ChartJS,
  Filler,
  Legend,
  LinearScale,
  LineElement,
  PointElement,
  Tooltip,
} from "chart.js";
import { Line } from "react-chartjs-2";
import type { ForecastSummary } from "../api/forecastApi";

ChartJS.register(CategoryScale, LinearScale, PointElement, LineElement, Tooltip, Legend, Filler);

type CashFlowChartProps = {
  forecast: ForecastSummary;
};

export function CashFlowChart({ forecast }: CashFlowChartProps) {
  const data = {
    labels: ["30 days", "60 days", "90 days"],
    datasets: [
      {
        label: "Projected cash balance",
        data: [forecast.cash30Days, forecast.cash60Days, forecast.cash90Days],
        borderColor: "#2563eb",
        backgroundColor: "rgba(37, 99, 235, 0.12)",
        fill: true,
        tension: 0.35,
      },
    ],
  };

  const options = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: {
        display: false,
      },
    },
    scales: {
      y: {
        ticks: {
          callback: (value: string | number) => `$${Number(value).toLocaleString()}`,
        },
      },
    },
  };

  return (
    <section className="panel chart-panel">
      <div className="panel-heading">
        <div>
          <p className="eyebrow">90-day forecast</p>
          <h2>Cash flow outlook</h2>
        </div>
        <span className={`risk-badge risk-${forecast.riskLevel.toLowerCase()}`}>
          {forecast.riskLevel}
        </span>
      </div>
      <div className="chart-frame">
        <Line data={data} options={options} />
      </div>
    </section>
  );
}
