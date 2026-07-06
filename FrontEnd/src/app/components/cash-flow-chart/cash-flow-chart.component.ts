import { AfterViewInit, Component, ElementRef, Input, OnChanges, OnDestroy, OnInit, SimpleChanges, ViewChild } from '@angular/core';
import { Chart, ChartConfiguration, CategoryScale, LinearScale, PointElement, LineElement, LineController, Tooltip, Legend, Filler } from 'chart.js';
import { Subscription } from 'rxjs';
import { ForecastSummary } from '../../services/forecast.service';
import { ThemeService, AppTheme } from '../../services/theme.service';

Chart.register(CategoryScale, LinearScale, PointElement, LineElement, LineController, Tooltip, Legend, Filler);

@Component({
  selector: 'app-cash-flow-chart',
  templateUrl: './cash-flow-chart.component.html',
  styleUrls: ['./cash-flow-chart.component.css']
})
export class CashFlowChartComponent implements OnInit, OnChanges, AfterViewInit, OnDestroy {
  @Input() forecast: ForecastSummary | null = null;
  @Input() safetyThreshold: number = 0;
  @ViewChild('chartCanvas') chartCanvas!: ElementRef<HTMLCanvasElement>;

  public chart?: Chart<'line'>;
  public chartOptions: ChartConfiguration<'line'>['options'] = {};
  public riskLevel = 'LOW';
  public currentTheme: AppTheme = 'dark';

  private themeSub?: Subscription;

  constructor(private themeService: ThemeService) { }

  /**
   * Initializes component subscriptions. Listens to theme changes.
   */
  ngOnInit(): void {
    this.themeSub = this.themeService.theme$.subscribe((theme) => {
      this.currentTheme = theme;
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
   * Adapts chart typography, gridlines, and legend text colors.
   * Forced to dark theme parameters to match the dashboard reference image.
   */
  private updateChartTheme(theme: AppTheme): void {
    const isLight = theme === 'light';
    const textColor = isLight ? '#64748b' : '#94a3b8';
    const gridColor = isLight ? 'rgba(15, 23, 42, 0.06)' : 'rgba(255, 255, 255, 0.04)';
    const tooltipBg = isLight ? '#1e293b' : '#111827';
    const tooltipBorder = isLight ? 'rgba(15, 23, 42, 0.1)' : 'rgba(255, 255, 255, 0.1)';

    this.chartOptions = {
      responsive: true,
      maintainAspectRatio: false,
      interaction: {
        mode: 'index',
        intersect: false
      },
      plugins: {
        legend: {
          display: false // Custom HTML legend is used instead
        },
        tooltip: {
          enabled: true,
          backgroundColor: tooltipBg,
          titleColor: '#ffffff',
          titleFont: {
            family: 'Inter, system-ui, sans-serif',
            size: 12,
            weight: 'bold'
          },
          bodyColor: '#e2e8f0',
          bodyFont: {
            family: 'Inter, system-ui, sans-serif',
            size: 11
          },
          borderColor: tooltipBorder,
          borderWidth: 1,
          padding: 10,
          displayColors: true,
          boxWidth: 8,
          boxHeight: 8,
          boxPadding: 4,
          usePointStyle: true,
          callbacks: {
            label: (context: any) => {
              let label = context.dataset.label || '';
              if (label) {
                label = label.replace(' Cash Balance', '').replace(' Projected', 'Forecast');
                label += ': ';
              }
              if (context.parsed.y !== null) {
                label += new Intl.NumberFormat('en-US', { style: 'currency', currency: 'EGP', maximumFractionDigits: 0 }).format(context.parsed.y);
              }
              return label;
            }
          }
        }
      },
      scales: {
        y: {
          border: {
            display: false
          },
          ticks: {
            color: textColor,
            font: {
              family: 'Inter, system-ui, sans-serif',
              size: 11,
              weight: 500
            },
            callback: (value: string | number) => {
              const val = Number(value);
              if (Math.abs(val) >= 1_000_000_000) {
                return `EGP ${(val / 1_000_000_000).toFixed(1)}B`;
              }
              if (Math.abs(val) >= 1_000_000) {
                return `EGP ${(val / 1_000_000).toFixed(1)}M`;
              }
              if (Math.abs(val) >= 1000) {
                return `EGP ${(val / 1000).toFixed(0)}k`;
              }
              return `EGP ${val}`;
            }
          },
          grid: {
            color: gridColor,
            drawTicks: false
          }
        },
        x: {
          border: {
            display: false
          },
          ticks: {
            color: textColor,
            font: {
              family: 'Inter, system-ui, sans-serif',
              size: 11,
              weight: 500
            },
            maxRotation: 0,
            autoSkip: true,
            maxTicksLimit: 8
          },
          grid: {
            display: false // No vertical grid lines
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

    let historical = this.forecast?.historicalPoints ? [...this.forecast.historicalPoints] : [];
    let predicted = this.forecast?.predictedPoints ? [...this.forecast.predictedPoints] : [];

    if (historical.length === 0 && predicted.length === 0) {
      const today = new Date();
      // Generate 10 historical points (one every 3 days, ending today)
      for (let i = 10; i >= 1; i--) {
        const d = new Date(today);
        d.setDate(today.getDate() - i * 3);
        historical.push({
          date: d.toISOString(),
          value: 0
        });
      }
      // Generate 30 predicted points (one every 3 days, starting today)
      for (let i = 0; i < 30; i++) {
        const d = new Date(today);
        d.setDate(today.getDate() + i * 3);
        predicted.push({
          date: d.toISOString(),
          value: 0
        });
      }
    }

    // Enforce 1/4 historical data and 3/4 forecasted data layout
    // Since forecast is 90 days, we take the last 30 historical points to achieve exactly a 1:3 ratio (30:90).
    if (predicted.length > 0) {
      const targetHistoricalCount = Math.round(predicted.length / 3);
      if (historical.length > targetHistoricalCount) {
        historical = historical.slice(-targetHistoricalCount);
      }
    }

    const monthNames = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
    const allDates = [...historical, ...predicted].map(p => {
      const d = new Date(p.date);
      return `${monthNames[d.getMonth()]} ${d.getDate()}`;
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

    // Setup canvas 2d context for gradients
    const ctx = this.chartCanvas.nativeElement.getContext('2d');
    let historicalGradient = 'rgba(0, 242, 254, 0.12)';
    let forecastGradient = 'rgba(139, 92, 246, 0.12)';

    if (ctx) {
      // Historical Gradient: Cyan
      const hGrad = ctx.createLinearGradient(0, 0, 0, 300);
      hGrad.addColorStop(0, 'rgba(0, 242, 254, 0.25)');
      hGrad.addColorStop(1, 'rgba(0, 242, 254, 0.0)');
      historicalGradient = hGrad as any;

      // Forecast Gradient: Purple
      const fGrad = ctx.createLinearGradient(0, 0, 0, 300);
      fGrad.addColorStop(0, 'rgba(139, 92, 246, 0.2)');
      fGrad.addColorStop(1, 'rgba(139, 92, 246, 0.0)');
      forecastGradient = fGrad as any;
    }

    const data = {
      labels: allDates,
      datasets: [
        {
          label: 'Historical',
          data: historicalData,
          borderColor: '#00f2fe',
          borderWidth: 3,
          backgroundColor: historicalGradient,
          fill: true,
          tension: 0.35,
          pointRadius: 0,
          pointHitRadius: 10,
          pointHoverRadius: 6,
          pointHoverBackgroundColor: '#ffffff',
          pointHoverBorderColor: '#00f2fe',
          pointHoverBorderWidth: 3
        },
        {
          label: 'Forecast',
          data: predictedData,
          borderColor: '#8b5cf6',
          borderWidth: 3,
          backgroundColor: forecastGradient,
          fill: true,
          tension: 0.35,
          pointRadius: 0,
          pointHitRadius: 10,
          pointHoverRadius: 6,
          pointHoverBackgroundColor: '#ffffff',
          pointHoverBorderColor: '#8b5cf6',
          pointHoverBorderWidth: 3
        },
        {
          label: 'Safety',
          data: safetyData,
          borderColor: '#ffb703',
          borderDash: [5, 5],
          backgroundColor: 'transparent',
          fill: false,
          pointRadius: 0,
          pointHoverRadius: 0,
          tension: 0,
          borderWidth: 1.8
        }
      ]
    };

    // Custom plugin to draw the "Safety" label directly on/above the safety threshold line
    const safetyLabelPlugin = {
      id: 'safetyLabel',
      afterDraw: (chart: any) => {
        const { ctx, scales: { y, x } } = chart;
        const yVal = y.getPixelForValue(this.safetyThreshold);
        const xVal = x.right;

        ctx.save();
        ctx.fillStyle = '#ffb703';
        ctx.font = 'bold 11px Inter, system-ui, sans-serif';
        ctx.textAlign = 'right';
        ctx.textBaseline = 'bottom';
        ctx.fillText('Safety', xVal - 8, yVal - 4);
        ctx.restore();
      }
    };

    // Custom plugin to draw a vertical hover line passing through the active tooltip index
    const hoverLinePlugin = {
      id: 'hoverLine',
      afterDraw: (chart: any) => {
        if (chart.tooltip?._active?.length) {
          const activePoint = chart.tooltip._active[0];
          const { ctx } = chart;
          const { x } = activePoint.element;
          const topY = chart.scales.y.top;
          const bottomY = chart.scales.y.bottom;
          const isLight = this.currentTheme === 'light';

          ctx.save();
          ctx.beginPath();
          ctx.moveTo(x, topY);
          ctx.lineTo(x, bottomY);
          ctx.lineWidth = 1;
          ctx.strokeStyle = isLight ? 'rgba(15, 23, 42, 0.15)' : 'rgba(255, 255, 255, 0.25)';
          ctx.stroke();
          ctx.restore();
        }
      }
    };

    if (this.chart) {
      this.chart.destroy();
    }

    this.chart = new Chart(this.chartCanvas.nativeElement, {
      type: 'line',
      data,
      options: this.chartOptions as any,
      plugins: [safetyLabelPlugin, hoverLinePlugin]
    });
  }
}

