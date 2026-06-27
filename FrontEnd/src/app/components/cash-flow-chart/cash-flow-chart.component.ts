import { AfterViewInit, Component, ElementRef, Input, OnChanges, SimpleChanges, ViewChild } from '@angular/core';
import { Chart, ChartConfiguration, CategoryScale, LinearScale, PointElement, LineElement, LineController, Tooltip, Legend, Filler } from 'chart.js';
import { ForecastSummary } from '../../services/forecast.service';

Chart.register(CategoryScale, LinearScale, PointElement, LineElement, LineController, Tooltip, Legend, Filler);

@Component({
  selector: 'app-cash-flow-chart',
  templateUrl: './cash-flow-chart.component.html',
  styleUrls: []
})
export class CashFlowChartComponent implements OnChanges, AfterViewInit {
  @Input() forecast: ForecastSummary | null = null;
  @Input() safetyThreshold: number = 0;
  @ViewChild('chartCanvas') chartCanvas!: ElementRef<HTMLCanvasElement>;

  public chart?: Chart<'line'>;
  public chartOptions: ChartConfiguration<'line'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: {
        display: true,
        position: 'top',
        labels: {
          color: '#94a3b8',
          boxWidth: 12
        }
      }
    },
    scales: {
      y: {
        ticks: {
          color: '#94a3b8',
          callback: (value: string | number) => `$${Number(value).toLocaleString()}`
        },
        grid: {
          color: 'rgba(148, 163, 184, 0.08)'
        }
      },
      x: {
        ticks: {
          color: '#94a3b8'
        },
        grid: {
          color: 'rgba(148, 163, 184, 0.08)'
        }
      }
    }
  };

  public riskLevel = 'LOW';

  ngAfterViewInit(): void {
    this.renderChart();
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['forecast'] || changes['safetyThreshold']) {
      this.riskLevel = this.forecast?.riskLevel ?? 'LOW';
      this.renderChart();
    }
  }

  private renderChart(): void {
    if (!this.chartCanvas) {
      return;
    }

    const historical = this.forecast?.historicalPoints || [];
    const predicted = this.forecast?.predictedPoints || [];

    const allDates = [...historical, ...predicted].map(p => {
      const d = new Date(p.date);
      return `${d.getMonth() + 1}/${d.getDate()}`;
    });

    // Historical line: null for future dates
    const historicalData = [
      ...historical.map(p => p.value),
      ...predicted.map(() => null)
    ];

    // Predicted line: null for past dates, except connect the last historical point
    const predictedData = [
      ...historical.map((p, i) => i === historical.length - 1 ? p.value : null),
      ...predicted.map(p => p.value)
    ];

    const safetyData = allDates.map(() => this.safetyThreshold);

    const data = {
      labels: allDates,
      datasets: [
        {
          label: 'Historical Cash Balance',
          data: historicalData,
          borderColor: '#2563eb', // Solid blue
          backgroundColor: 'rgba(37, 99, 235, 0.12)',
          fill: true,
          tension: 0.35,
          pointRadius: 0
        },
        {
          label: 'Projected Cash Balance',
          data: predictedData,
          borderColor: '#8b5cf6', // Purple for AI forecast
          borderDash: [5, 5],
          backgroundColor: 'transparent',
          fill: false,
          tension: 0.35,
          pointRadius: 0
        },
        {
          label: 'Safety Threshold',
          data: safetyData,
          borderColor: '#ef4444',
          borderDash: [6, 6],
          backgroundColor: 'transparent',
          fill: false,
          pointRadius: 0,
          tension: 0
        }
      ]
    };

    if (this.chart) {
      this.chart.data = data;
      this.chart.update();
      return;
    }

    this.chart = new Chart(this.chartCanvas.nativeElement, {
      type: 'line',
      data,
      options: this.chartOptions
    });
  }
}
