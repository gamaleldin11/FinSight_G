import { Component, OnInit } from "@angular/core";
import { FormBuilder, FormGroup, Validators } from "@angular/forms";
import { Router } from "@angular/router";
import { ScenarioService } from "../../../services/scenario.service";
import { NotificationService } from "../../../services/notification.service";
import {
  ScenarioType,
  CreateScenarioEventDto,
} from "../../../Models/scenario.model";

@Component({
  selector: "app-scenario-builder",
  templateUrl: "./scenario-builder.component.html",
  styleUrls: ["./scenario-builder.component.css"],
})
export class ScenarioBuilderComponent implements OnInit {
  step = 1;
  scenarioForm!: FormGroup;
  tempEvents: CreateScenarioEventDto[] = [];
  loading = false;
  errorMessage = "";

  scenarioTypes: { label: string; value: ScenarioType; helper: string }[] = [
    {
      label: "Hire",
      value: "Hire",
      helper:
        "Simulate hiring a new team member and its recurring salary/onboarding impact.",
    },
    {
      label: "Investor",
      value: "Investor",
      helper:
        "Compare different term sheets, funding offers, equity dilution, or debt rates.",
    },
    {
      label: "Event",
      value: "Event",
      helper:
        "Model specific business opportunities, marketing campaigns, or one-off expenditures.",
    },
  ];

  constructor(
    private fb: FormBuilder,
    private scenarioService: ScenarioService,
    private router: Router,
    private notificationService: NotificationService,
  ) {}

  ngOnInit(): void {
    this.scenarioForm = this.fb.group({
      name: ["", [Validators.required, Validators.maxLength(200)]],
      scenarioType: ["Hire", Validators.required],
      horizonDays: [
        90,
        [Validators.required, Validators.min(30), Validators.max(365)],
      ],
    });
  }

  get scenarioType(): ScenarioType {
    return this.scenarioForm.get("scenarioType")?.value;
  }

  goToStep2(): void {
    if (this.scenarioForm.invalid) {
      this.scenarioForm.markAllAsTouched();
      this.notificationService.warning(
        "Please fill in the scenario details before continuing.",
        "Scenario setup",
      );
      return;
    }
    this.step = 2;
  }

  onEventsReady(events: CreateScenarioEventDto[]): void {
    this.tempEvents = events;
    this.step = 3;
  }

  goBack(): void {
    if (this.step > 1) {
      this.step--;
    } else {
      this.router.navigate(["/app/scenario-simulator"]);
    }
  }

  runSimulation(): void {
    this.loading = true;
    this.errorMessage = "";
    this.notificationService.info(
      "Creating your scenario...",
      "Scenario builder",
    );

    const formVal = this.scenarioForm.value;

    // 1. Create the scenario
    this.scenarioService
      .createScenario({
        name: formVal.name,
        scenarioType: formVal.scenarioType,
        horizonDays: formVal.horizonDays,
      })
      .subscribe({
        next: (scenario) => {
          // 2. Add all events
          const eventRequests = this.tempEvents.map((ev) =>
            this.scenarioService.addEvent(scenario.id, ev),
          );

          // Run all event insertions sequentially or in parallel
          import("rxjs").then(({ forkJoin }) => {
            forkJoin(eventRequests).subscribe({
              next: () => {
                // Check if we need to navigate to comparison (if Investor type and > 1 event)
                this.notificationService.success(
                  "Scenario created successfully.",
                  "Scenario ready",
                );
                if (
                  scenario.scenarioType === "Investor" &&
                  this.tempEvents.length > 1
                ) {
                  this.router.navigate([
                    "/app/scenarios",
                    scenario.id,
                    "compare",
                  ]);
                } else {
                  this.router.navigate([
                    "/app/scenarios",
                    scenario.id,
                    "results",
                  ]);
                }
              },
              error: (err) => {
                this.loading = false;
                this.errorMessage = "Failed to add events to scenario.";
                this.notificationService.danger(
                  this.errorMessage,
                  "Scenario update failed",
                );
              },
            });
          });
        },
        error: () => {
          this.loading = false;
          this.errorMessage = "Failed to create scenario.";
          this.notificationService.danger(
            this.errorMessage,
            "Scenario creation failed",
          );
        },
      });
  }
}
