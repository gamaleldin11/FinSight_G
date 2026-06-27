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

    const isDark = this.themeService.currentTheme === 'dark';
    const accentLineColor = isDark ? '#00d9ff' : '#3b82f6';
    const accentFillColor = isDark ? 'rgba(0, 217, 255, 0.06)' : 'rgba(59, 130, 246, 0.06)';
    const safetyLineColor = isDark ? '#ff4d5e' : '#ef4444';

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
          borderColor: accentLineColor,
          backgroundColor: accentFillColor,
          fill: true,
          tension: 0.35,
          borderWidth: 2,
          pointBackgroundColor: accentLineColor
        },
        {
          label: 'Safety Threshold',
          data: [
            this.safetyThreshold,
            this.safetyThreshold,
            this.safetyThreshold
          ],
          borderColor: safetyLineColor,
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
