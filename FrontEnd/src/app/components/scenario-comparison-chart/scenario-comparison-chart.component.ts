import {
  AfterViewInit,
  Component,
  ElementRef,
  Input,
  OnChanges,
  SimpleChanges,
  ViewChild,
} from "@angular/core";
import {
  Chart,
  ChartConfiguration,
  CategoryScale,
  LinearScale,
  PointElement,
  LineElement,
  LineController,
  Tooltip,
  Legend,
  Filler,
} from "chart.js";

Chart.register(
  CategoryScale,
  LinearScale,
  PointElement,
  LineElement,
  LineController,
  Tooltip,
  Legend,
  Filler,
);

@Component({
  selector: "app-scenario-comparison-chart",
  templateUrl: "./scenario-comparison-chart.component.html",
  styleUrls: ["./scenario-comparison-chart.component.css"],
})
export class ScenarioComparisonChartComponent
  implements OnChanges, AfterViewInit
{
  @Input() labels: string[] = [];
  @Input() baselineData: number[] = [];
  @Input() scenarioData: number[] = [];

  @ViewChild("chartCanvas") chartCanvas!: ElementRef<HTMLCanvasElement>;
  public chart?: Chart<"line">;

  public chartOptions: ChartConfiguration<"line">["options"] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: {
        display: true,
        position: "top",
      },
      tooltip: {
        mode: "index",
        intersect: false,
      },
    },
    scales: {
      x: {
        grid: {
          display: false,
        },
      },
      y: {
        type: "linear",
        position: "left",
        grid: {
          color: "rgba(148, 163, 184, 0.15)",
        },
        ticks: {
          callback: (value: string | number) =>
            `$${Number(value).toLocaleString()}`,
        },
      },
    },
  };

  ngOnChanges(changes: SimpleChanges): void {
    if (
      changes["baselineData"] ||
      changes["scenarioData"] ||
      changes["labels"]
    ) {
      this.renderChart();
    }
  }

  ngAfterViewInit(): void {
    this.renderChart();
  }

  private renderChart(): void {
    if (!this.chartCanvas) {
      return;
    }

    const data = {
      labels: this.labels,
      datasets: [
        {
          label: "Baseline cash",
          data: this.baselineData,
          borderColor: "#2563eb",
          backgroundColor: "rgba(37, 99, 235, 0.16)",
          tension: 0.35,
          fill: false,
          yAxisID: "y",
        },
        {
          label: "Scenario cash",
          data: this.scenarioData,
          borderColor: "#22d3ee",
          backgroundColor: "rgba(34, 211, 238, 0.16)",
          tension: 0.35,
          fill: false,
          borderDash: [6, 4],
          yAxisID: "y",
        },
      ],
    };

    if (this.chart) {
      this.chart.data = data;
      this.chart.update();
      return;
    }

    this.chart = new Chart(this.chartCanvas.nativeElement, {
      type: "line",
      data,
      options: this.chartOptions,
    });
  }
}
