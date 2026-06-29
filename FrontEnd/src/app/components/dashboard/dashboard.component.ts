import { Component, OnInit, effect } from "@angular/core";
import { Router } from "@angular/router";
import { AuthService } from "../../services/auth.service";
import { DashboardStateService } from "../../services/dashboard-state.service";

@Component({
  selector: "app-dashboard",
  templateUrl: "./dashboard.component.html",
  styleUrls: ["./dashboard.component.css"],
})
export class DashboardComponent implements OnInit {
  thresholdInput = "";
  isSavingThreshold = false;

  constructor(
    public state: DashboardStateService,
    private auth: AuthService,
    private router: Router,
  ) {
    effect(() => {
      const profile = this.state.userProfile();
      if (profile) {
        this.thresholdInput = profile.cashThreshold.toString();
      }
    });
  }

  ngOnInit(): void {
    this.state.loadAll();
  }

  private syncThresholdInput(): void {
    const profile = this.state.userProfile();
    if (profile) {
      this.thresholdInput = profile.cashThreshold.toString();
    }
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
    this.state.updateCashThreshold(value);
    this.isSavingThreshold = false;
    this.syncThresholdInput();
  }

  generateForecast(): void {
    this.state.generateForecast();
  }

  advanceTime(): void {
    this.state.advanceTime();
  }

  logout(): void {
    this.auth.logout();
    this.router.navigate(["/login"]);
  }
}
