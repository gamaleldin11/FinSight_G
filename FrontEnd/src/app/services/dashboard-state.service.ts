import { Injectable, signal, computed } from "@angular/core";
import {
  ForecastSummary,
  ForecastService,
  InvoiceBill,
} from "./forecast.service";
import { AuthService, UserProfile } from "./auth.service";
import { Observable } from "rxjs";
import { finalize, tap } from "rxjs/operators";

@Injectable({
  providedIn: "root",
})
export class DashboardStateService {
  // Writable signals
  public userProfile = signal<UserProfile | null>(null);
  public forecast = signal<ForecastSummary | null>(null);
  public invoices = signal<InvoiceBill[]>([]);
  public isLoading = signal<boolean>(false);
  public error = signal<string | null>(null);

  constructor(
    private authService: AuthService,
    private forecastService: ForecastService,
  ) {}

  public loadAll(): void {
    this.isLoading.set(true);
    this.error.set(null);

    this.authService.getProfile().subscribe({
      next: (profile) => {
        this.userProfile.set(profile);

        // Load forecast
        this.forecastService.getLatestForecast().subscribe({
          next: (f) => this.forecast.set(f),
          error: (err) => {
            console.error("Forecast error", err);
            // Don't fail the whole dashboard if forecast is missing
          },
        });

        // Load invoices (first page)
        this.forecastService.getInvoices(1, 20).subscribe({
          next: (inv) => this.invoices.set(inv.data),
          error: (err: any) => console.error("Invoices error", err),
        });
      },
      error: (err) => {
        this.error.set("Failed to load user profile.");
        console.error(err);
      },
      complete: () => {
        this.isLoading.set(false);
      },
    });
  }

  public generateForecast(): void {
    this.isLoading.set(true);
    this.forecastService
      .generateForecast()
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: (f) => this.forecast.set(f),
        error: (err) => this.error.set("Failed to generate forecast."),
      });
  }

  public advanceTime(): void {
    this.isLoading.set(true);
    this.forecastService
      .advanceTime()
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: (res) => {
          console.log(res);
          // After time advances, reload everything to get new forecast and balances
          this.loadAll();
        },
        error: (err) => this.error.set("Failed to advance time."),
      });
  }

  public updateCashThreshold(
    cashThreshold: number,
  ): Observable<{ message: string; cashThreshold: number }> {
    this.isLoading.set(true);
    this.error.set(null);

    return this.authService.updateCashThreshold(cashThreshold).pipe(
      tap((res) => {
        const currentProfile = this.userProfile();
        if (currentProfile) {
          this.userProfile.set({
            ...currentProfile,
            cashThreshold: res.cashThreshold,
          });
        }
      }),
      finalize(() => this.isLoading.set(false)),
    );
  }
}
