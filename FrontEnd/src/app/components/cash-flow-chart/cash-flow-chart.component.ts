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
  @ViewChild('chartCanvas') chartCanvas!: ElementRef<HTMLCanvasElement>;

  public chart?: Chart<'line'>;
  public chartOptions: ChartConfiguration<'line'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: {
        display: false
      }
    },
    scales: {
      y: {
        ticks: {
          callback: (value: string | number) => `$${Number(value).toLocaleString()}`
        }
      }
    }
  };

  public riskLevel = 'LOW';

  ngAfterViewInit(): void {
    this.renderChart();
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['forecast']) {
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
