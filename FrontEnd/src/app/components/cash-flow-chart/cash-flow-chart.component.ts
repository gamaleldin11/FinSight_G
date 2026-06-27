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

    const data = {
      labels: ['30 days', '60 days', '90 days'],
      datasets: [
        {
          label: 'Projected cash balance',
          data: [
            this.forecast?.cash30Days ?? 0,
            this.forecast?.cash60Days ?? 0,
            this.forecast?.cash90Days ?? 0
          ],
          borderColor: '#2563eb',
          backgroundColor: 'rgba(37, 99, 235, 0.12)',
          fill: true,
          tension: 0.35
        },
        {
          label: 'Safety Threshold',
          data: [
            this.safetyThreshold,
            this.safetyThreshold,
            this.safetyThreshold
          ],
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
