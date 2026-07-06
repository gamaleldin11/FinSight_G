import { Component, OnInit, OnDestroy } from "@angular/core";
import { ActivatedRoute, Router } from "@angular/router";
import { Subscription } from "rxjs";
import { ScenarioService } from "../../../services/scenario.service";
import { NotificationService } from "../../../services/notification.service";
import {
  Scenario,
  ScenarioResult,
  ScenarioAlert,
} from "../../../Models/scenario.model";
import { Alert, AlertSeverity } from "../../../Models/alert.model";

@Component({
  selector: "app-scenario-results",
  templateUrl: "./scenario-results.component.html",
  styleUrls: ["./scenario-results.component.css"],
})
export class ScenarioResultsComponent implements OnInit, OnDestroy {
  scenarioId = 0;
  scenarioName = "";
  loading = true;
  statusText = "Running scenario analysis... this can take a few seconds.";
  errorMessage = "";
  result: ScenarioResult | null = null;
  mappedAlerts: Alert[] = [];
  verdictText = "";
  verdictClass = "";
  scenarioStatus = "";

  private sub?: Subscription;

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private scenarioService: ScenarioService,
    private notificationService: NotificationService,
  ) {}

  ngOnInit(): void {
    this.route.params.subscribe((params) => {
      this.scenarioId = +params["id"];
      if (this.scenarioId) {
        this.fetchScenarioAndSimulate();
      }
    });
  }

  ngOnDestroy(): void {
    if (this.sub) {
      this.sub.unsubscribe();
    }
  }

  fetchScenarioAndSimulate(): void {
    this.loading = true;
    this.errorMessage = "";

    // Load scenario metadata first
    this.scenarioService.getScenario(this.scenarioId).subscribe({
      next: (scenario) => {
        this.scenarioName = scenario.name;
        this.scenarioStatus = scenario.status;
        
        if (["Simulated", "Applied", "Rejected"].includes(this.scenarioStatus)) {
          this.statusText = "Loading scenario results...";
          this.scenarioService.getLatestResult(this.scenarioId).subscribe({
            next: (res) => {
              if (res) {
                this.result = res;
                this.mapAndSortAlerts(res.alerts);
                this.computeVerdict(res.alerts);
                this.loading = false;
              } else {
                this.triggerSimulation();
              }
            },
            error: () => this.triggerSimulation()
          });
        } else {
          this.triggerSimulation();
        }
      },
      error: () => {
        this.loading = false;
        this.errorMessage = "Failed to load scenario details.";
        this.notificationService.danger(
          this.errorMessage,
          "Scenario load failed",
        );
      },
    });
  }

  forceRetry(): void {
    this.loading = true;
    this.errorMessage = "";
    this.triggerSimulation();
  }

  triggerSimulation(): void {
    this.sub = this.scenarioService.simulate(this.scenarioId).subscribe({
      next: (simResponse) => {
        this.statusText = "Simulating cash flow and querying AI Analyst...";
        this.poll(simResponse.scenarioForecastId);
      },
      error: () => {
        this.loading = false;
        this.errorMessage = "Failed to initialize simulation on backend.";
        this.notificationService.danger(this.errorMessage, "Simulation failed");
      },
    });
  }

  poll(forecastId: number): void {
    this.sub = this.scenarioService.pollResult(forecastId).subscribe({
      next: (res) => {
        this.result = res;
        this.mapAndSortAlerts(res.alerts);
        this.computeVerdict(res.alerts);
        this.loading = false;
      },
      error: (err) => {
        this.loading = false;
        this.errorMessage = err.message || "Langflow agent failed to respond.";
        this.notificationService.danger(
          this.errorMessage,
          "Scenario analysis failed",
        );
      },
    });
  }

  mapAndSortAlerts(scenarioAlerts: ScenarioAlert[]): void {
    if (!scenarioAlerts) {
      this.mappedAlerts = [];
      return;
    }

    // Sort: Critical (3) -> High (2) -> Medium (1)
    const severityWeight = (sev: string): number => {
      if (sev === "Critical") return 3;
      if (sev === "High") return 2;
      return 1;
    };

    const sorted = [...scenarioAlerts].sort(
      (a, b) => severityWeight(b.severity) - severityWeight(a.severity),
    );

    this.mappedAlerts = sorted.map((sa, idx) => {
      let mappedSev: AlertSeverity = "info";
      if (sa.severity === "Critical") mappedSev = "critical";
      else if (sa.severity === "High") mappedSev = "warning";

      return {
        id: idx,
        message: sa.message,
        severity: mappedSev,
        recommendation: sa.suggestedAction,
        isRead: false,
        createdAt: new Date().toISOString(),
        detectedAgo: "Simulated Alert",
      };
    });
  }

  computeVerdict(alerts: ScenarioAlert[]): void {
    if (!alerts || alerts.length === 0) {
      this.verdictText = "Safe to apply";
      this.verdictClass = "verdict-safe";
      return;
    }

    const hasCritical = alerts.some((a) => a.severity === "Critical");
    const hasHigh = alerts.some((a) => a.severity === "High");

    if (hasCritical) {
      this.verdictText = "Do not apply without changes";
      this.verdictClass = "verdict-danger";
    } else if (hasHigh) {
      this.verdictText = "Apply with caution";
      this.verdictClass = "verdict-warning";
    } else {
      this.verdictText = "Safe to apply";
      this.verdictClass = "verdict-safe";
    }
  }

  applyScenario(): void {
    this.scenarioService.updateStatus(this.scenarioId, "Applied").subscribe({
      next: (scenario) => {
        this.scenarioStatus = scenario.status;
        this.notificationService.success(
          "Scenario applied successfully.",
          "Scenario updated",
        );
        this.router.navigate(["/app/scenarios"]);
      },
      error: () => {
        this.errorMessage = "Failed to apply scenario.";
        this.notificationService.danger(
          this.errorMessage,
          "Scenario apply failed",
        );
      },
    });
  }

  rejectScenario(): void {
    this.scenarioService.updateStatus(this.scenarioId, "Rejected").subscribe({
      next: (scenario) => {
        this.scenarioStatus = scenario.status;
        this.notificationService.success(
          "Scenario rejected successfully.",
          "Scenario updated",
        );
        this.router.navigate(["/app/scenarios"]);
      },
      error: () => {
        this.errorMessage = "Failed to reject scenario.";
        this.notificationService.danger(
          this.errorMessage,
          "Scenario reject failed",
        );
      },
    });
  }

  backToList(): void {
    this.router.navigate(["/app/scenarios"]);
  }
}
