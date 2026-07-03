import {
  Component,
  OnInit,
  AfterViewInit,
  ViewChild,
  ElementRef
} from '@angular/core';

import {
  Chart,
  registerables
} from 'chart.js';

import { AdminService } from '../../services/admin.service';
import { AdminDashboard } from '../../Models/admin-dashboard';
import { AuthService } from '../../services/auth.service';
import { Router } from '@angular/router';

Chart.register(...registerables);

@Component({
  selector: 'app-admin-dashboard',
  templateUrl: './admin-dashboard.html',
  styleUrls: ['./admin-dashboard.css']
})
export class AdminDashboardComponent implements OnInit, AfterViewInit {

  dashboard!: AdminDashboard;

  loading = true;

  private viewInitialized = false;

  @ViewChild('usersChart')
  usersChartCanvas!: ElementRef<HTMLCanvasElement>;

  @ViewChild('revenueChart')
  revenueChartCanvas!: ElementRef<HTMLCanvasElement>;

  private usersChart?: Chart;
  private revenueChart?: Chart;

  constructor(private adminService: AdminService,private auth: AuthService,
      private router: Router) {}

  ngOnInit(): void {
    this.loadDashboard();
  }

  ngAfterViewInit(): void {
    this.viewInitialized = true;

    if (!this.loading) {
      setTimeout(() => this.createCharts());
    }
  }

  loadDashboard(): void {

    this.loading = true;

    this.adminService.getDashboard().subscribe({

      next: (data) => {

        console.log("Dashboard Response:", data);

        this.dashboard = data;

        this.loading = false;

        if (this.viewInitialized) {
          setTimeout(() => this.createCharts());
        }

      },

      error: (err) => {

        console.error("Dashboard Error", err);

        this.loading = false;

      }

    });

  }

  //====================================================
  // CREATE BOTH CHARTS
  //====================================================

  createCharts(): void {

    if (!this.usersChartCanvas || !this.revenueChartCanvas) {
      return;
    }

    this.createUsersChart();

    this.createRevenueChart();

  }

  //====================================================
  // DOUGHNUT
  //====================================================

  createUsersChart(): void {

    if (this.usersChart) {
      this.usersChart.destroy();
    }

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

              display: false

            }

          }

        }

      }

    );

  }

  //====================================================
  // LINE CHART
  //====================================================

  createRevenueChart(): void {

    if (this.revenueChart) {
      this.revenueChart.destroy();
    }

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

                color: '#ffffff',

                font: {

                  size: 13

                }

              }

            }

          },

          scales: {

            x: {

              ticks: {

                color: '#9FB3C8'

              },

              grid: {

                color: 'rgba(255,255,255,.05)'

              }

            },

            y: {

              beginAtZero: true,

              ticks: {

                color: '#9FB3C8'

              },

              grid: {

                color: 'rgba(255,255,255,.05)'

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

   logout(): void {
    this.auth.logout();
    this.router.navigate(["/login"]);
  }

}