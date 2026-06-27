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
        console.error('Failed to load profile, using dummy profile.', err);
        if (!this.userProfile) {
          this.userProfile = {
            fullName: "Demo User",
            email: "demo@example.com",
            userName: "demouser",
            role: "Owner",
            companyName: "Acme Industries Demo",
            cashBalance: 42380,
            cashThreshold: 15000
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
        console.warn('Forecast data not available, falling back to dummy cash outlook.');
        this.forecast = {
          forecastDate: new Date().toISOString(),
          cash30Days: 45000,
          cash60Days: 38000,
          cash90Days: 52000,
          revenue30Days: 128940,
          expense30Days: 94210,
          riskLevel: 'Medium',
          aiExplanation: 'This is a simulation using mock financial data. To sync live figures, upload your daily bank statement CSVs in the Data Upload Center or run the generator job.'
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
        if (invoices && invoices.length > 0) {
          this.invoices = invoices;
        } else {
          this.useDummyInvoices();
        }
      },
      error: (err) => {
        console.error('Failed to load invoices, using dummy ledger data.', err);
        this.useDummyInvoices();
      }
    });
  }

  /**
   * Fills the upcoming movements ledger with dummy invoices/bills for demonstration.
   */
  private useDummyInvoices(): void {
    this.invoices = [
      {
        invoiceBillId: 1,
        invoiceNumber: "INV-2026-001",
        vendorCustomer: "Acme Corp",
        issueDate: new Date(Date.now() - 5 * 24 * 60 * 60 * 1000).toISOString(),
        dueDate: new Date(Date.now() + 10 * 24 * 60 * 60 * 1000).toISOString(),
        amount: 8400,
        type: "Receivable",
        status: "Pending"
      },
      {
        invoiceBillId: 2,
        invoiceNumber: "BILL-889",
        vendorCustomer: "AWS Cloud",
        issueDate: new Date(Date.now() - 3 * 24 * 60 * 60 * 1000).toISOString(),
        dueDate: new Date(Date.now() + 5 * 24 * 60 * 60 * 1000).toISOString(),
        amount: 2150,
        type: "Payable",
        status: "Pending"
      },
      {
        invoiceBillId: 3,
        invoiceNumber: "PAY-BATCH-06",
        vendorCustomer: "Employee Payroll",
        issueDate: new Date(Date.now() - 1 * 24 * 60 * 60 * 1000).toISOString(),
        dueDate: new Date(Date.now() + 3 * 24 * 60 * 60 * 1000).toISOString(),
        amount: 38400,
        type: "Payable",
        status: "Pending"
      }
    ];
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
