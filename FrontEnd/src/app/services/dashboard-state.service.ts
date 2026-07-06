import { Injectable, signal, computed } from "@angular/core";
import {
  ForecastSummary,
  ForecastService,
  InvoiceBill,
} from "./forecast.service";
import { AuthService, UserProfile } from "./auth.service";
import { Observable, forkJoin, of } from "rxjs";
import { finalize, tap, catchError } from "rxjs/operators";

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

  public loadAll(forceLoader: boolean = false): void {
    if (forceLoader || !this.userProfile()) {
      this.isLoading.set(true);
    }
    this.error.set(null);

    forkJoin({
      profile: this.authService.getProfile(),
      forecast: this.forecastService.getLatestForecast().pipe(
        catchError((err) => {
          console.error("Forecast error", err);
          return of(null);
        })
      ),
      invoices: this.forecastService.getInvoices(1, 20).pipe(
        catchError((err) => {
          console.error("Invoices error", err);
          return of({ data: [], totalRecords: 0, pageNumber: 1, pageSize: 20 });
        })
      ),
    }).subscribe({
      next: (res) => {
        this.userProfile.set(res.profile);
        this.forecast.set(res.forecast);
        this.invoices.set(res.invoices?.data || []);
      },
      error: (err) => {
        this.error.set("Failed to load user profile.");
        console.error(err);
        this.isLoading.set(false);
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

  public advanceTime(days: number = 1): void {
    this.isLoading.set(true);
    this.forecastService
      .advanceTime(days)
      .subscribe({
        next: (res) => {
          console.log(res);
          // After time advances, reload everything to get new forecast and balances (forcing the loader to stay active)
          this.loadAll(true);
        },
        error: (err) => {
          this.error.set(`Failed to advance time by ${days} days.`);
          this.isLoading.set(false);
        },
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
