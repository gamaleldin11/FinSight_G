import { Component, OnInit } from "@angular/core";
import { Router } from "@angular/router";
import { ScenarioService } from "../../../services/scenario.service";
import { NotificationService } from "../../../services/notification.service";
import { Scenario, ScenarioStatus } from "../../../Models/scenario.model";

@Component({
  selector: "app-scenario-list",
  templateUrl: "./scenario-list.component.html",
  styleUrls: ["./scenario-list.component.css"],
})
export class ScenarioListComponent implements OnInit {
  scenarios: Scenario[] = [];
  loading = true;
  error = "";

  constructor(
    private scenarioService: ScenarioService,
    private router: Router,
    private notificationService: NotificationService,
  ) {}

  ngOnInit(): void {
    this.scenarioService.getAllScenarios().subscribe({
      next: (data) => {
        this.scenarios = data;
        this.loading = false;
      },
      error: () => {
        this.error = "Failed to load scenarios.";
        this.loading = false;
        this.notificationService.danger(
          this.error,
          "Scenario list load failed",
        );
      },
    });
  }

  createNew(): void {
    this.router.navigate(["/app/scenarios/new"]);
  }

  viewResults(scenario: Scenario): void {
    if (
      scenario.scenarioType === "Investor" &&
      this.hasMultipleInvestorOptions(scenario)
    ) {
      this.router.navigate(["/app/scenarios", scenario.id, "compare"]);
    } else {
      this.router.navigate(["/app/scenarios", scenario.id, "results"]);
    }
  }

  hasMultipleInvestorOptions(scenario: Scenario): boolean {
    const groupKeys = scenario.events
      .filter((e) => e.groupKey)
      .map((e) => e.groupKey!);
    return (
      new Set(groupKeys).size > 0 &&
      scenario.events.filter((e) => e.groupKey).length > 1
    );
  }

  badgeClass(status: ScenarioStatus): string {
    const map: Record<ScenarioStatus, string> = {
      Draft: "badge-draft",
      Simulated: "badge-simulated",
      Applied: "badge-applied",
      Rejected: "badge-rejected",
    };
    return map[status] ?? "badge-draft";
  }

  formatDate(dateStr: string): string {
    return new Date(dateStr).toLocaleDateString("en-US", {
      year: "numeric",
      month: "short",
      day: "numeric",
    });
  }
}
