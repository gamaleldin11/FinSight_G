import { Component, OnInit, effect, OnDestroy } from "@angular/core";
import { Router } from "@angular/router";
import { Subscription } from "rxjs";
import { AuthService } from "../../services/auth.service";
import { DashboardStateService } from "../../services/dashboard-state.service";
import { SignalrService } from "../../services/signalr.service";

@Component({
  selector: "app-dashboard",
  templateUrl: "./dashboard.component.html",
  styleUrls: ["./dashboard.component.css"],
})
export class DashboardComponent implements OnInit, OnDestroy {
  thresholdInput = "";
  isSavingThreshold = false;
  isEditingThreshold = false;
  thresholdFeedback = "";
  private signalRSub?: Subscription;

  constructor(
    public state: DashboardStateService,
    private auth: AuthService,
    private router: Router,
    private signalR: SignalrService,
  ) {
    effect(() => {
      const profile = this.state.userProfile();
      if (profile) {
        const nextValue = profile.cashThreshold.toString();
        if (!this.isEditingThreshold || this.thresholdInput === "") {
          this.thresholdInput = nextValue;
        }
      }
    });
  }

  ngOnInit(): void {
    this.signalR.startConnection();
    this.signalRSub = this.signalR.forecastUpdate$.subscribe(() => {
      // Whenever the AI completes or updates the forecast, we reload the dashboard state!
      this.state.loadAll();
    });
    this.state.loadAll();
  }

  ngOnDestroy(): void {
    if (this.signalRSub) {
      this.signalRSub.unsubscribe();
    }
  }

  /** An accountant who registered but hasn't been assigned to a company yet. */
  get isUnassignedAccountant(): boolean {
    const profile = this.state.userProfile();
    return this.auth.getRole() === "Accountant" && !!profile && !profile.hasCompany;
  }

  private syncThresholdInput(): void {
    const profile = this.state.userProfile();
    if (profile) {
      this.thresholdInput = profile.cashThreshold.toString();
    }
  }

  startEditingThreshold(): void {
    this.thresholdFeedback = "";
    this.syncThresholdInput();
    this.isEditingThreshold = true;
  }

  cancelThresholdEdit(): void {
    this.syncThresholdInput();
    this.isEditingThreshold = false;
    this.thresholdFeedback = "";
  }

  onThresholdInputChange(): void {
    const value = Number(this.thresholdInput);
    if (!Number.isFinite(value) || value < 0) {
      this.thresholdInput =
        this.state.userProfile()?.cashThreshold?.toString() ?? "";
      return;
    }

    this.thresholdInput = value.toString();
  }

  saveThreshold(): void {
    const value = Number(this.thresholdInput);
    if (!Number.isFinite(value) || value < 0) {
      this.thresholdInput =
        this.state.userProfile()?.cashThreshold?.toString() ?? "";
      return;
    }

    this.isSavingThreshold = true;
    this.thresholdFeedback = "";

    this.state.updateCashThreshold(value).subscribe({
      next: () => {
        this.isEditingThreshold = false;
        this.thresholdFeedback = "Threshold updated successfully.";
      },
      error: () => {
        this.thresholdFeedback = "Unable to update the threshold right now.";
        this.syncThresholdInput();
      },
      complete: () => {
        this.isSavingThreshold = false;
      },
    });
  }

  generateForecast(): void {
    this.state.generateForecast();
  }

  advanceTime(days: number = 1): void {
    this.state.advanceTime(days);
  }

  formatCompactCurrency(value: number): string {
    if (value === undefined || value === null) return "";
    return new Intl.NumberFormat("en-EG", {
      style: "currency",
      currency: "EGP",
      notation: "compact",
      maximumFractionDigits: 1,
    })
      .format(value)
      .replace("EGP", "E£");
  }

  getBreachDays(): number | null {
    const f = this.state.forecast();
    const profile = this.state.userProfile();
    if (!f || !profile || !f.predictedPoints) return null;

    const threshold = profile.cashThreshold;
    const index = f.predictedPoints.findIndex((p) => p.value < threshold);
    return index !== -1 ? index + 1 : null;
  }

  getBreachMessage(): string {
    const breachDay = this.getBreachDays();
    if (breachDay !== null) {
      return `Forecasted to breach safety cushion in ${breachDay} days.`;
    }
    const risk = this.state.forecast()?.riskLevel?.toLowerCase();
    if (risk === "low") {
      return "No cash cushion breach predicted in the next 90 days.";
    }
    return "Cushion is stable for the near future.";
  }

  logout(): void {
    this.auth.logout();
    this.router.navigate(["/login"]);
  }
}
