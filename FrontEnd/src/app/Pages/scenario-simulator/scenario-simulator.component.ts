import { Component, OnInit } from "@angular/core";
import { FormBuilder, FormGroup, Validators } from "@angular/forms";
import {
  ForecastService,
  ForecastSummary,
} from "../../services/forecast.service";

interface ScenarioCategory {
  label: string;
  value: string;
  helper: string;
}

interface DurationOption {
  label: string;
  value: number;
}

@Component({
  selector: "app-scenario-simulator",
  templateUrl: "./scenario-simulator.component.html",
  styleUrls: ["./scenario-simulator.component.css"],
})
export class ScenarioSimulatorComponent implements OnInit {
  scenarioForm!: FormGroup;
  baseline: ForecastSummary | null = null;
  baselineCash: number[] = [0, 0, 0];
  scenarioCash: number[] = [0, 0, 0];
  labels = ["30 days", "60 days", "90 days"];
  selectedScenarioDescription = "";
  loading = false;
  errorMessage = "";

  categories: ScenarioCategory[] = [
    {
      label: "Revenue increase",
      value: "revenue-increase",
      helper: "Boost cash flow by growing revenue around the selected horizon.",
    },
    {
      label: "Cost savings",
      value: "cost-savings",
      helper: "Reduce spending and improve cash flow over the scenario window.",
    },
    {
      label: "One-time expense",
      value: "one-time-expense",
      helper: "Simulate a single cash outflow at the chosen horizon.",
    },
    {
      label: "Seasonal opportunity",
      value: "seasonal-opportunity",
      helper:
        "Apply a temporary cash uplift from a short-term business opportunity.",
    },
  ];

  durationOptions: DurationOption[] = [
    { label: "30 days", value: 30 },
    { label: "60 days", value: 60 },
    { label: "90 days", value: 90 },
  ];

  constructor(
    private fb: FormBuilder,
    private forecastService: ForecastService,
  ) {}

  ngOnInit(): void {
    this.scenarioForm = this.fb.group({
      amount: [1500, [Validators.required, Validators.min(100)]],
      duration: [30, [Validators.required]],
      category: ["revenue-increase", [Validators.required]],
    });

    this.scenarioForm.valueChanges.subscribe(() => {
      if (this.baseline) {
        this.updateScenario();
      }
    });

    this.loadBaselineForecast();
  }

  get amountControl() {
    return this.scenarioForm.get("amount");
  }

  get durationControl() {
    return this.scenarioForm.get("duration");
  }

  get categoryControl() {
    return this.scenarioForm.get("category");
  }

  get categoryHelper(): string {
    const categoryValue = this.categoryControl?.value;
    return this.categories.find((item) => item.value === categoryValue)?.helper ?? "";
  }

  loadBaselineForecast(): void {
    this.loading = true;
    this.errorMessage = "";

    this.forecastService.getLatestForecast().subscribe({
      next: (forecast) => {
        this.baseline = forecast;
        this.baselineCash = [
          forecast.cash30Days,
          forecast.cash60Days,
          forecast.cash90Days,
        ];
        this.updateScenario();
      },
      error: () => {
        this.errorMessage =
          "Unable to load baseline forecast data. Please try again later.";
      },
      complete: () => {
        this.loading = false;
      },
    });
  }

  updateScenario(): void {
    if (!this.baseline) {
      return;
    }

    const amount = Number(this.amountControl?.value);
    const duration = Number(this.durationControl?.value);
    const category = String(this.categoryControl?.value);

    if (!amount || amount <= 0) {
      this.errorMessage = "Please enter a valid scenario amount.";
      return;
    }

    this.errorMessage = "";
    this.scenarioCash = this.buildScenarioCash(
      this.baselineCash,
      amount,
      duration,
      category,
    );
    this.selectedScenarioDescription = this.buildScenarioDescription(
      amount,
      duration,
      category,
    );
  }

  private buildScenarioCash(
    baseline: number[],
    amount: number,
    duration: number,
    category: string,
  ): number[] {
    const durationIndex = this.durationOptions.findIndex(
      (option) => option.value === duration,
    );
    return baseline.map((base, index) => {
      const isAtOrAfter = index >= durationIndex;
      switch (category) {
        case "revenue-increase":
          return base + amount * (isAtOrAfter ? 1.0 : 0.6);
        case "cost-savings":
          return base + amount * (isAtOrAfter ? 1.0 : 0.45);
        case "seasonal-opportunity":
          return base + amount * (isAtOrAfter ? 0.85 : 0.25);
        case "one-time-expense":
          return isAtOrAfter ? base - amount : base;
        default:
          return base;
      }
    });
  }

  private buildScenarioDescription(
    amount: number,
    duration: number,
    category: string,
  ): string {
    const categoryText =
      this.categories.find((item) => item.value === category)?.label ??
      "Scenario";
    switch (category) {
      case "revenue-increase":
        return `Adding $${amount.toLocaleString()} in revenue impact over ${duration} days enhances cash flow across the selected horizon.`;
      case "cost-savings":
        return `Capturing $${amount.toLocaleString()} in cost savings starting at ${duration} days improves your scenario cash position.`;
      case "seasonal-opportunity":
        return `A seasonal opportunity worth $${amount.toLocaleString()} is modeled beginning at ${duration} days to show short-term cash upside.`;
      case "one-time-expense":
        return `A one-time expense of $${amount.toLocaleString()} at ${duration} days reduces scenario cash on that horizon.`;
      default:
        return `${categoryText} scenario changes are reflected in the chart below.`;
    }
  }
}
