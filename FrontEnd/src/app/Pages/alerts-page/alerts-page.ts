import {
  Component,
  ChangeDetectionStrategy,
  ChangeDetectorRef,
  OnInit
} from '@angular/core';
import { Alert } from '../../Models/alert.model';
import { AlertService } from '../../services/alert.service';

@Component({
  selector: 'app-alerts-page',
  templateUrl: './alerts-page.html',
  styleUrls: ['./alerts-page.css'],
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class AlertsPageComponent implements OnInit {
  alerts: Alert[] = [];
  loading = false;

  // default
  theme: 'dark' | 'light' = 'dark';

  constructor(
    private alertService: AlertService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.detectTheme();
    this.loadAlerts();
  }

  private detectTheme(): void {
    const shell = document.querySelector('.dashboard-shell');
    if (shell?.classList.contains('theme-light')) {
      this.theme = 'light';
    } else {
      this.theme = 'dark';
    }
  }

  loadAlerts(): void {
    this.loading = true;

    this.alertService.getAllAlerts().subscribe({
      next: (data) => {
        this.alerts = data || [];
        this.loading = false;
        this.cdr.markForCheck();
      },
      error: (err) => {
        console.error('Failed to load alerts', err);
        this.loading = false;
        this.cdr.markForCheck();
      }
    });
  }

  onMarkAsRead(alert: Alert): void {
    if (alert.isRead) return;

    this.alertService.markAsRead(alert.id).subscribe({
      next: () => {
        this.alerts = this.alerts.map(a =>
          a.id === alert.id ? { ...a, isRead: true } : a
        );
        this.cdr.markForCheck();
      },
      error: (err) => {
        console.error('Failed to mark alert as read', err);
      }
    });
  }

  onApplyRecommendation(alert: Alert): void {
    this.alertService.applyRecommendation(alert.id).subscribe({
      next: () => {
        console.log('Recommendation applied successfully for alert', alert.id);
      },
      error: (err) => {
        console.error('Failed to apply recommendation', err);
      }
    });
  }
}