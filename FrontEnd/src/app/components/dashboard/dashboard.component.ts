import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { ForecastService, ForecastSummary, InvoiceBill } from '../../services/forecast.service';
import { AuthService, UserProfile } from '../../services/auth.service';

@Component({
  selector: 'app-dashboard',
  templateUrl: './dashboard.component.html',
  styleUrls: ['./dashboard.component.css']
})
export class DashboardComponent implements OnInit {
  /** Holds the active forecast summary details including risk outlook. */
  forecast: ForecastSummary | null = null;

  /** Holds the current user's profile and associated company metrics. */
  userProfile: UserProfile | null = null;

  /** Holds list of upcoming receivables and payables for the current company. */
  invoices: InvoiceBill[] = [];

  /** Holds any error messages encountered during data fetching. */
  error = '';

  /** Flag to track loading state for primary forecast operations. */
  isLoading = true;

  /** Flag to track background forecast generation state. */
  isGenerating = false;

  constructor(
    private forecastService: ForecastService,
    private auth: AuthService,
    private router: Router
  ) {}

  /**
   * Initializes the dashboard by fetching user profile, forecast summary, and invoices.
   */
  ngOnInit(): void {
    this.loadProfile();
    this.loadForecast();
    this.loadInvoices();
  }

  /**
   * Retrieves user profile details and company threshold parameters from the backend.
   */
  loadProfile(): void {
    this.auth.getProfile().subscribe({
      next: (profile) => (this.userProfile = profile),
      error: (err) => {
        console.error('Failed to load profile, using baseline profile.', err);
        if (!this.userProfile) {
          this.userProfile = {
            fullName: "Owner",
            email: "",
            userName: "",
            role: "Owner",
            companyName: "My Company",
            cashBalance: 0,
            cashThreshold: 0
          };
        }
      }
    });
  }

  /**
   * Retrieves the latest computed daily cash flow forecast parameters from the backend.
   */
  loadForecast(): void {
    this.error = '';
    this.isLoading = true;
    this.forecastService.getLatestForecast().subscribe({
      next: (forecast) => (this.forecast = forecast),
      error: () => {
        console.warn('Forecast data not available, using baseline cash outlook.');
        this.forecast = {
          forecastDate: new Date().toISOString(),
          cash30Days: 0,
          cash60Days: 0,
          cash90Days: 0,
          revenue30Days: 0,
          expense30Days: 0,
          riskLevel: 'Low Risk',
          aiExplanation: 'No cash flow forecast data is available. Please navigate to the Data Upload section and import your daily bank statements and open invoices to enable virtual CFO forecasting and insights.'
        };
        this.isLoading = false;
      },
      complete: () => (this.isLoading = false)
    });
  }

  /**
   * Retrieves list of invoices and bills to represent upcoming cash movements.
   */
  loadInvoices(): void {
    this.forecastService.getInvoices().subscribe({
      next: (invoices) => {
        this.invoices = invoices || [];
      },
      error: (err) => {
        console.error('Failed to load invoices, setting empty state ledger.', err);
        this.invoices = [];
      }
    });
  }



  /**
   * Requests the backend to run the daily forecasting job and fetch the updated result.
   */
  generateForecast(): void {
    this.error = '';
    this.isGenerating = true;

    this.forecastService.generateForecast().subscribe({
      next: (forecast) => {
        this.forecast = forecast;
        this.loadProfile(); // refresh current cash balance if updated
        this.loadInvoices(); // refresh invoice state
      },
      error: () => {
        this.error = 'Forecast could not be generated right now.';
      },
      complete: () => {
        this.isGenerating = false;
      }
    });
  }

  /**
   * Cleans up the active session token and navigates back to the Login screen.
   */
  logout(): void {
    this.auth.logout();
    this.router.navigate(['/login']);
  }
}
