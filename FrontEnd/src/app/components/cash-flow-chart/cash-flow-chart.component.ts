import { AfterViewInit, Component, ElementRef, Input, OnChanges, OnDestroy, OnInit, SimpleChanges, ViewChild } from '@angular/core';
import { Chart, ChartConfiguration, CategoryScale, LinearScale, PointElement, LineElement, LineController, Tooltip, Legend, Filler } from 'chart.js';
import { Subscription } from 'rxjs';
import { ForecastSummary } from '../../services/forecast.service';
import { ThemeService, AppTheme } from '../../services/theme.service';

Chart.register(CategoryScale, LinearScale, PointElement, LineElement, LineController, Tooltip, Legend, Filler);

@Component({
  selector: 'app-cash-flow-chart',
  templateUrl: './cash-flow-chart.component.html',
  styleUrls: []
})
export class CashFlowChartComponent implements OnInit, OnChanges, AfterViewInit, OnDestroy {
  @Input() forecast: ForecastSummary | null = null;
  @Input() safetyThreshold: number = 0;
  @ViewChild('chartCanvas') chartCanvas!: ElementRef<HTMLCanvasElement>;

  public chart?: Chart<'line'>;
  public chartOptions: ChartConfiguration<'line'>['options'] = {};
  public riskLevel = 'LOW';
  
  private themeSub?: Subscription;

  constructor(private themeService: ThemeService) {}

  /**
   * Initializes component subscriptions. Listens to theme changes.
   */
  ngOnInit(): void {
    this.themeSub = this.themeService.theme$.subscribe((theme) => {
      this.updateChartTheme(theme);
      this.renderChart();
    });
  }

  /**
   * Cleans up theme subscriptions to prevent memory leaks.
   */
  ngOnDestroy(): void {
    this.themeSub?.unsubscribe();
  }

  ngAfterViewInit(): void {
    this.renderChart();
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['forecast'] || changes['safetyThreshold']) {
      this.riskLevel = this.forecast?.riskLevel ?? 'LOW';
      this.renderChart();
    }
  }

  /**
   * Adapts chart typography, gridlines, and legend text colors according to dark/light theme state.
   */
  private updateChartTheme(theme: AppTheme): void {
    const isDark = theme === 'dark';
    const textColor = isDark ? '#94a3b8' : '#475569';
    const gridColor = isDark ? 'rgba(255, 255, 255, 0.05)' : 'rgba(15, 23, 42, 0.05)';

    this.chartOptions = {
      responsive: true,
      maintainAspectRatio: false,
      plugins: {
        legend: {
          display: true,
          position: 'top',
          labels: {
            color: textColor,
            boxWidth: 12,
            font: {
              family: 'Inter, system-ui, sans-serif',
              size: 12,
              weight: 'bold'
            }
          }
        },
        tooltip: {
          backgroundColor: isDark ? '#0b1b29' : '#ffffff',
          titleColor: isDark ? '#f8fafc' : '#0f172a',
          bodyColor: isDark ? '#94a3b8' : '#475569',
          borderColor: isDark ? 'rgba(255,255,255,0.08)' : 'rgba(15,23,42,0.08)',
          borderWidth: 1
        }
      },
      scales: {
        y: {
          ticks: {
            color: textColor,
            font: {
              family: 'Inter, system-ui, sans-serif',
              size: 11
            },
            callback: (value: string | number) => `$${Number(value).toLocaleString()}`
          },
          grid: {
            color: gridColor
          }
        },
        x: {
          ticks: {
            color: textColor,
            font: {
              family: 'Inter, system-ui, sans-serif',
              size: 11
            }
          },
          grid: {
            color: gridColor
          }
        }
      }
    };

    if (this.chart) {
      this.chart.options = this.chartOptions as any;
    }
  }

  /**
   * Renders or updates the forecast line graph and safety limit dataset.
   */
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
          tension: 0,
          borderWidth: 1.8
        }
      ]
    };

    if (this.chart) {
      this.chart.data = data;
      this.chart.options = this.chartOptions as any;
      this.chart.update();
      return;
    }

    this.chart = new Chart(this.chartCanvas.nativeElement, {
      type: 'line',
      data,
      options: this.chartOptions as any
    });
  }
}
