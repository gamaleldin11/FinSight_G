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
  isEditingThreshold = false;
  thresholdFeedback = "";

  constructor(
    public state: DashboardStateService,
    private auth: AuthService,
    private router: Router,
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
    this.state.loadAll();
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

  advanceTime(): void {
    this.state.advanceTime();
  }

  logout(): void {
    this.auth.logout();
    this.router.navigate(["/login"]);
  }
}
