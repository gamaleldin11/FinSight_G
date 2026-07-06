import {
  Component,
  EventEmitter,
  ChangeDetectionStrategy,
  ChangeDetectorRef,
  Input,
  Output,
  OnChanges,
  SimpleChanges
} from '@angular/core';
import { CommonModule } from '@angular/common';

import { AlertCardComponent } from '../alert-card/alert-card.component';
import { Alert, AlertSeverity, AlertStatusFilter } from '../../Models/alert.model';

@Component({
  selector: 'app-alert-list',
  standalone: true,
  imports: [CommonModule, AlertCardComponent],
  templateUrl: './alerts-list.component.html',
  styleUrls: ['./alerts-list.component.css'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AlertListComponent implements OnChanges {
  @Input() alerts: Alert[] = [];
  @Input() loading = false;

  @Output() markAsRead = new EventEmitter<Alert>();
  @Output() applyRecommendation = new EventEmitter<Alert>();

  private _alerts: Alert[] = [];

  activeSeverity: AlertSeverity | null = null;
  activeStatus: AlertStatusFilter = 'all';

  filteredAlerts: Alert[] = [];

  constructor(private cdr: ChangeDetectorRef) {}

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['alerts']) {
      this._alerts = [...(this.alerts || [])];
      this.applyFilters();
      this.cdr.markForCheck();
    }
  }

  get unreadCount(): number {
    return this._alerts.filter(a => !a.isRead).length;
  }

  get showNoAlertsState(): boolean {
    return !this.loading && this._alerts.length === 0;
  }

  get showFilterEmptyState(): boolean {
    return !this.loading && this._alerts.length > 0 && this.filteredAlerts.length === 0;
  }

  setSeverityFilter(severity: AlertSeverity | null): void {
    this.activeSeverity = severity;
    this.applyFilters();
    this.cdr.markForCheck();
  }

  setStatusFilter(status: AlertStatusFilter): void {
    this.activeStatus = status;
    this.applyFilters();
    this.cdr.markForCheck();
  }

  private applyFilters(): void {
    let result = [...this._alerts];

    // filter by read status
    if (this.activeStatus === 'read') {
      result = result.filter(a => a.isRead);
    } else if (this.activeStatus === 'unread') {
      result = result.filter(a => !a.isRead);
    }

    // filter by severity
    if (this.activeSeverity !== null) {
      result = result.filter(a => a.severity === this.activeSeverity);
    }

    // sort: purely by time issued descending (newest first)
    result.sort((a, b) => {
      return new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime();
    });

    this.filteredAlerts = result;
  }

  trackById(_: number, alert: Alert): number {
    return alert.id;
  }

  onMarkAsRead(alert: Alert): void {
    this.markAsRead.emit(alert);
  }

  onApplyRecommendation(alert: Alert): void {
    this.applyRecommendation.emit(alert);
  }
}