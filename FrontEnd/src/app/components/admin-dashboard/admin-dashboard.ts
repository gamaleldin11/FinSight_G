import {
  Component,
  OnInit,
  AfterViewInit,
  ViewChild,
  ElementRef,
  OnDestroy
} from '@angular/core';

import {
  Chart,
  registerables
} from 'chart.js';

import { Subscription } from 'rxjs';

import { AdminService } from '../../services/admin.service';
import { AdminDashboard } from '../../Models/admin-dashboard';
import { AuthService } from '../../services/auth.service';
import { Router } from '@angular/router';
import { ThemeService } from '../../services/theme.service';

Chart.register(...registerables);

@Component({
  selector: 'app-admin-dashboard',
  templateUrl: './admin-dashboard.html',
  styleUrls: ['./admin-dashboard.css']
})
export class AdminDashboardComponent
  implements OnInit, AfterViewInit, OnDestroy {

  dashboard!: AdminDashboard;

  loading = true;

  private viewInitialized = false;

  private themeSubscription?: Subscription;

  @ViewChild('usersChart')
  usersChartCanvas!: ElementRef<HTMLCanvasElement>;

  @ViewChild('revenueChart')
  revenueChartCanvas!: ElementRef<HTMLCanvasElement>;

  private usersChart?: Chart;
  private revenueChart?: Chart;

  constructor(
    private adminService: AdminService,
    private auth: AuthService,
    private router: Router,
    public themeService: ThemeService
  ) {}

  ngOnInit(): void {

    this.loadDashboard();

    this.themeSubscription = this.themeService.theme$.subscribe(() => {

      if (!this.loading && this.viewInitialized) {
        setTimeout(() => this.createCharts());
      }

    });

  }

  ngAfterViewInit(): void {

    this.viewInitialized = true;

    if (!this.loading) {
      setTimeout(() => this.createCharts());
    }

  }

  ngOnDestroy(): void {

    this.themeSubscription?.unsubscribe();

    this.usersChart?.destroy();
    this.revenueChart?.destroy();

  }

  loadDashboard(): void {

    this.loading = true;

    this.adminService.getDashboard().subscribe({

      next: (data) => {

        this.dashboard = data;

        this.loading = false;

        if (this.viewInitialized) {
          setTimeout(() => this.createCharts());
        }

      },

      error: (err) => {

        console.error(err);

        this.loading = false;

      }

    });

  }

  //====================================================
  // CREATE CHARTS
  //====================================================

  createCharts(): void {

    if (!this.usersChartCanvas || !this.revenueChartCanvas) {
      return;
    }

    this.createUsersChart();
    this.createRevenueChart();

  }

  //====================================================
  // USERS CHART
  //====================================================

  createUsersChart(): void {

    if (this.usersChart) {
      this.usersChart.destroy();
    }

    const isDark = this.themeService.currentTheme === 'dark';

    const legendColor = isDark ? '#ffffff' : '#0f172a';

    this.usersChart = new Chart(
      this.usersChartCanvas.nativeElement,
      {

        type: 'doughnut',

        data: {

          labels: [

            'Admins',

            'Owners',

            'Accountants'

          ],

          datasets: [

            {

              data: [

                this.dashboard.admins,

                this.dashboard.owners,

                this.dashboard.accountants

              ],

              backgroundColor: [

                '#2D9CFF',

                '#27D980',

                '#F2C94C'

              ],

              borderWidth: 0,

              hoverOffset: 10

            }

          ]

        },

        options: {

          responsive: true,

          maintainAspectRatio: false,

          cutout: '72%',

          plugins: {

            legend: {

              display: false,

              labels: {

                color: legendColor

              }

            }

          }

        }

      }

    );

  }

  //====================================================
  // REVENUE CHART
  //====================================================

  createRevenueChart(): void {

    if (this.revenueChart) {
      this.revenueChart.destroy();
    }

    const isDark = this.themeService.currentTheme === 'dark';

    const legendColor = isDark
      ? '#ffffff'
      : '#0f172a';

    const textColor = isDark
      ? '#9FB3C8'
      : '#64748B';

    const gridColor = isDark
      ? 'rgba(255,255,255,.05)'
      : 'rgba(15,23,42,.08)';

    this.revenueChart = new Chart(
      this.revenueChartCanvas.nativeElement,
      {

        type: 'line',

        data: {

          labels: this.dashboard.revenueExpense.map(x => x.day),

          datasets: [

            {

              label: 'Revenue',

              data: this.dashboard.revenueExpense.map(x => Number(x.revenue)),

              borderColor: '#27D980',

              backgroundColor: 'rgba(39,217,128,.15)',

              fill: true,

              tension: .4,

              borderWidth: 3,

              pointRadius: 3

            },

            {

              label: 'Expenses',

              data: this.dashboard.revenueExpense.map(x => Number(x.expense)),

              borderColor: '#FF6B6B',

              backgroundColor: 'rgba(255,107,107,.12)',

              fill: true,

              tension: .4,

              borderWidth: 3,

              pointRadius: 3

            }

          ]

        },

        options: {

          responsive: true,

          maintainAspectRatio: false,

          interaction: {

            intersect: false,

            mode: 'index'

          },

          plugins: {

            legend: {

              labels: {

                color: legendColor,

                font: {

                  size: 13

                }

              }

            }

          },

          scales: {

            x: {

              ticks: {

                color: textColor

              },

              grid: {

                color: gridColor

              }

            },

            y: {

              beginAtZero: true,

              ticks: {

                color: textColor

              },

              grid: {

                color: gridColor

              }

            }

          }

        }

      }

    );

  }

  //====================================================
  // ROLE BADGE
  //====================================================

  getRoleClass(role: string): string {

    switch (role) {

      case 'Admin':
        return 'admin-role';

      case 'Owner':
      case 'SME Owner':
        return 'owner-role';

      case 'Accountant':
        return 'accountant-role';

      default:
        return '';

    }

  }

  //====================================================
  // THEME
  //====================================================

  toggleTheme(): void {

    this.themeService.toggleTheme();

  }

  get isDarkTheme(): boolean {

    return this.themeService.currentTheme === 'dark';

  }

  //====================================================
  // LOGOUT
  //====================================================

  logout(): void {

    this.auth.logout();

    this.router.navigate(['/login']);

  }

}