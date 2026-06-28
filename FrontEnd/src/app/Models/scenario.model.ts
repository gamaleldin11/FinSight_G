// ─── Scenario Simulator TypeScript models ──────────────────────────────────────

export type ScenarioType = 'Hire' | 'Investor' | 'Event' | 'Mixed';
export type ScenarioStatus = 'Draft' | 'Simulated' | 'Applied' | 'Rejected';
export type ScenarioEventType = 'Hire' | 'InvestmentEquity' | 'Event';

export interface Scenario {
  id: number;
  name: string;
  scenarioType: ScenarioType;
  status: ScenarioStatus;
  horizonDays: number;
  createdAt: string;
  updatedAt: string;
  events: ScenarioEvent[];
}

export interface ScenarioEvent {
  id: number;
  scenarioId: number;
  eventType: ScenarioEventType;
  label: string;
  startDate: string;
  endDate?: string;
  oneTimeAmount?: number;
  recurringAmount?: number;
  recurringGrowthPct?: number;
  isActive: boolean;
  groupKey?: string;
  createdAt: string;
}

export interface ScenarioAlert {
  alertType: 'ThresholdBreach' | 'TrendDownward';
  severity: 'Medium' | 'High' | 'Critical';
  message: string;
  suggestedAction: string;
}

export interface ScenarioResult {
  scenarioForecastId: number;
  scenarioId: number;
  aiExplanation: string;
  alerts: ScenarioAlert[];
}

export interface CreateScenarioDto {
  name: string;
  scenarioType: ScenarioType;
  horizonDays?: number;
}

export interface CreateScenarioEventDto {
  eventType?: ScenarioEventType;
  label: string;
  startDate: string;
  endDate?: string;
  oneTimeAmount?: number;
  recurringAmount?: number;
  recurringGrowthPct?: number;
  groupKey?: string;
  isActive?: boolean;
}

export interface InvestorComparisonItem {
  investorEventId: number;
  label: string;
  scenarioForecastId: number;
}
