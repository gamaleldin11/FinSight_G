import { Injectable } from '@angular/core';
import { HttpClient, HttpResponse } from '@angular/common/http';
import {
  Observable,
  interval,
  switchMap,
  filter,
  take,
  timeout,
  throwError,
  map,
  catchError
} from 'rxjs';
import { environment } from '../../environments/environment';
import {
  Scenario,
  ScenarioResult,
  CreateScenarioDto,
  CreateScenarioEventDto,
  InvestorComparisonItem
} from '../Models/scenario.model';

const BASE = `${environment.apiUrl}/scenarios`;

@Injectable({ providedIn: 'root' })
export class ScenarioService {
  constructor(private http: HttpClient) {}

  // ─── Scenarios CRUD ──────────────────────────────────────────────────────────

  createScenario(dto: CreateScenarioDto): Observable<Scenario> {
    return this.http.post<Scenario>(BASE, dto);
  }

  getScenario(id: number): Observable<Scenario> {
    return this.http.get<Scenario>(`${BASE}/${id}`);
  }

  getAllScenarios(): Observable<Scenario[]> {
    return this.http.get<Scenario[]>(BASE);
  }

  // ─── Events ──────────────────────────────────────────────────────────────────

  addEvent(scenarioId: number, dto: CreateScenarioEventDto): Observable<any> {
    return this.http.post(`${BASE}/${scenarioId}/events`, dto);
  }

  patchEvent(scenarioId: number, eventId: number, dto: Partial<CreateScenarioEventDto & { isActive: boolean }>): Observable<any> {
    return this.http.patch(`${BASE}/${scenarioId}/events/${eventId}`, dto);
  }

  deleteEvent(scenarioId: number, eventId: number): Observable<any> {
    return this.http.delete(`${BASE}/${scenarioId}/events/${eventId}`);
  }

  // ─── Simulate ────────────────────────────────────────────────────────────────

  simulate(scenarioId: number): Observable<{ scenarioForecastId: number; status: string }> {
    return this.http.post<{ scenarioForecastId: number; status: string }>(
      `${BASE}/${scenarioId}/simulate`,
      {}
    );
  }

  getLatestResult(scenarioId: number): Observable<ScenarioResult | null> {
    return this.http.get<ScenarioResult | null>(`${BASE}/${scenarioId}/latest-result`, { observe: 'response' })
      .pipe(
        map(res => res.status === 204 ? null : res.body)
      );
  }

  // ─── Poll result ─────────────────────────────────────────────────────────────

  /**
   * Polls the result endpoint every 2 seconds.
   * Resolves when the agent posts a result (HTTP 200).
   * Throws after 30 seconds if no result arrives.
   */
  pollResult(scenarioForecastId: number): Observable<ScenarioResult> {
    return interval(2000).pipe(
      switchMap(() =>
        this.http.get<ScenarioResult>(
          `${environment.apiUrl}/scenarios/forecast/${scenarioForecastId}/result`,
          { observe: 'response' }
        )
      ),
      filter((res: HttpResponse<ScenarioResult>) => res.status === 200 && res.body !== null),
      take(1),
      map((res: HttpResponse<ScenarioResult>) => res.body!),
      timeout({
        each: 30000,
        with: () =>
          throwError(
            () =>
              new Error(
                'Scenario analysis is taking longer than expected — Langflow may be unavailable.'
              )
          )
      })
    );
  }

  // ─── Investor Comparison ─────────────────────────────────────────────────────

  compareInvestors(
    scenarioId: number,
    investorEventIds: number[]
  ): Observable<InvestorComparisonItem[]> {
    return this.http.post<InvestorComparisonItem[]>(
      `${BASE}/${scenarioId}/compare-investors`,
      { investorEventIds }
    );
  }

  // ─── Status ──────────────────────────────────────────────────────────────────

  updateStatus(scenarioId: number, status: 'Applied' | 'Rejected'): Observable<Scenario> {
    return this.http.patch<Scenario>(`${BASE}/${scenarioId}/status`, { status });
  }
}
