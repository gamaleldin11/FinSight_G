import { Component, OnInit, OnDestroy } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { Subscription, forkJoin } from 'rxjs';
import { ScenarioService } from '../../../services/scenario.service';
import { Scenario, ScenarioResult, ScenarioAlert, ScenarioEvent } from '../../../Models/scenario.model';
import { Alert, AlertSeverity } from '../../../Models/alert.model';

interface ComparisonColumn {
  investorEventId: number;
  label: string;
  scenarioForecastId: number;
  loading: boolean;
  errorMessage: string;
  result: ScenarioResult | null;
  mappedAlerts: Alert[];
  verdictText: string;
  verdictClass: string;
  lowestBalance?: number;
}

@Component({
  selector: 'app-investor-comparison',
  templateUrl: './investor-comparison.component.html',
  styleUrls: ['./investor-comparison.component.css']
})
export class InvestorComparisonComponent implements OnInit, OnDestroy {
  scenarioId = 0;
  scenarioName = '';
  loadingOverview = true;
  errorMessageOverview = '';
  columns: ComparisonColumn[] = [];
  
  private pollSubscriptions: Subscription[] = [];
  private mainSub?: Subscription;

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private scenarioService: ScenarioService
  ) {}

  ngOnInit(): void {
    this.route.params.subscribe(params => {
      this.scenarioId = params['id'];
      if (this.scenarioId) {
        this.loadScenarioAndCompare();
      }
    });
  }

  ngOnDestroy(): void {
    if (this.mainSub) this.mainSub.unsubscribe();
    this.pollSubscriptions.forEach(sub => sub.unsubscribe());
  }

  loadScenarioAndCompare(): void {
    this.loadingOverview = true;
    this.errorMessageOverview = '';

    this.scenarioService.getScenario(this.scenarioId).subscribe({
      next: (scenario) => {
        this.scenarioName = scenario.name;
        
        // Find investor events
        const investorEvents = scenario.events.filter(e => 
          e.eventType === 'InvestmentEquity' 
        );

        if (investorEvents.length <= 1) {
          this.loadingOverview = false;
          this.errorMessageOverview = 'Investor comparison requires at least 2 investor options modeled on this scenario.';
          return;
        }

        const investorEventIds = investorEvents.map(e => e.id);
        
        // Call compare-investors endpoint on backend
        this.mainSub = this.scenarioService.compareInvestors(this.scenarioId, investorEventIds).subscribe({
          next: (items) => {
            this.columns = items.map(item => ({
              investorEventId: item.investorEventId,
              label: item.label,
              scenarioForecastId: item.scenarioForecastId,
              loading: true,
              errorMessage: '',
              result: null,
              mappedAlerts: [],
              verdictText: 'Pending...',
              verdictClass: ''
            }));
            this.loadingOverview = false;

            // Start polling each forecast independently
            this.columns.forEach((col, idx) => {
              this.pollColumnResult(col, idx);
            });
          },
          error: () => {
            this.loadingOverview = false;
            this.errorMessageOverview = 'Failed to initialize comparison runs on server.';
          }
        });
      },
      error: () => {
        this.loadingOverview = false;
        this.errorMessageOverview = 'Failed to load scenario details.';
      }
    });
  }

  pollColumnResult(col: ComparisonColumn, index: number): void {
    const sub = this.scenarioService.pollResult(col.scenarioForecastId).subscribe({
      next: (res) => {
        col.result = res;
        this.mapAndSortAlerts(col, res.alerts);
        this.computeVerdict(col, res.alerts);
        col.loading = false;
      },
      error: (err) => {
        col.loading = false;
        col.errorMessage = err.message || 'Langflow agent failed to respond.';
        col.verdictText = 'Error';
        col.verdictClass = 'verdict-danger';
      }
    });
    this.pollSubscriptions.push(sub);
  }

  mapAndSortAlerts(col: ComparisonColumn, scenarioAlerts: ScenarioAlert[]): void {
    if (!scenarioAlerts) {
      col.mappedAlerts = [];
      return;
    }

    const severityWeight = (sev: string): number => {
      if (sev === 'Critical') return 3;
      if (sev === 'High') return 2;
      return 1;
    };

    const sorted = [...scenarioAlerts].sort((a, b) => severityWeight(b.severity) - severityWeight(a.severity));

    col.mappedAlerts = sorted.map((sa, idx) => {
      let mappedSev: AlertSeverity = 'info';
      if (sa.severity === 'Critical') mappedSev = 'critical';
      else if (sa.severity === 'High') mappedSev = 'warning';

      return {
        id: idx,
        message: sa.message,
        severity: mappedSev,
        recommendation: sa.suggestedAction,
        isRead: false,
        createdAt: new Date().toISOString(),
        detectedAgo: 'Simulated Alert'
      };
    });
  }

  computeVerdict(col: ComparisonColumn, alerts: ScenarioAlert[]): void {
    if (!alerts || alerts.length === 0) {
      col.verdictText = 'Safe to apply';
      col.verdictClass = 'verdict-safe';
      return;
    }

    const hasCritical = alerts.some(a => a.severity === 'Critical');
    const hasHigh = alerts.some(a => a.severity === 'High');

    if (hasCritical) {
      col.verdictText = 'Do not apply without changes';
      col.verdictClass = 'verdict-danger';
    } else if (hasHigh) {
      col.verdictText = 'Apply with caution';
      col.verdictClass = 'verdict-warning';
    } else {
      col.verdictText = 'Safe to apply';
      col.verdictClass = 'verdict-safe';
    }
  }

  backToList(): void {
    this.router.navigate(['/app/scenario-simulator']);
  }
}
