import { Injectable, OnDestroy } from '@angular/core';
import { Subscription, interval, startWith, switchMap, filter, catchError, of, Subject } from 'rxjs';
import { AlertService } from './alert.service';
import { AuthService } from './auth.service';
import { NotificationService } from './notification.service';
import { Alert } from '../Models/alert.model';

@Injectable({
  providedIn: 'root'
})
export class AlertNotificationService implements OnDestroy {
  private pollingSub?: Subscription;
  private seenAlertIds = new Set<number>();
  private readonly refreshAlertsSubject = new Subject<void>();
  public readonly refreshAlerts$ = this.refreshAlertsSubject.asObservable();

  constructor(
    private alertService: AlertService,
    private authService: AuthService,
    private notificationService: NotificationService
  ) {
    this.loadSeenAlertIds();
    this.startPolling();
  }

  private loadSeenAlertIds(): void {
    try {
      const stored = sessionStorage.getItem('seen_alert_ids');
      if (stored) {
        const ids: number[] = JSON.parse(stored);
        ids.forEach(id => this.seenAlertIds.add(id));
      }
    } catch (e) {
      console.error('Failed to parse seen alert IDs from session storage', e);
    }
  }

  private saveSeenAlertIds(): void {
    try {
      sessionStorage.setItem('seen_alert_ids', JSON.stringify(Array.from(this.seenAlertIds)));
    } catch (e) {
      console.error('Failed to save seen alert IDs to session storage', e);
    }
  }

  public startPolling(): void {
    if (this.pollingSub) return;

    // Poll every 20 seconds
    this.pollingSub = interval(20000).pipe(
      startWith(0),
      filter(() => this.authService.isAuthenticated),
      switchMap(() => this.alertService.getUnreadAlerts().pipe(
        catchError(err => {
          console.error('Failed to poll unread alerts', err);
          return of([] as Alert[]);
        })
      ))
    ).subscribe((unreadAlerts) => {
      let hasNew = false;
      unreadAlerts.forEach(alert => {
        if (!this.seenAlertIds.has(alert.id)) {
          this.seenAlertIds.add(alert.id);
          hasNew = true;

          // Trigger a toaster notification for all severities
          const title = alert.severity === 'critical' ? 'Critical CFO Alert' :
                        alert.severity === 'warning' ? 'CFO Warning' : 'CFO Information';

          if (alert.severity === 'critical') {
            this.notificationService.danger(alert.message, title);
          } else if (alert.severity === 'warning') {
            this.notificationService.warning(alert.message, title);
          } else {
            // Info: toaster only — no email
            this.notificationService.info(alert.message, title);
          }

          // Critical & Warning: also send an email to the user
          if (alert.severity === 'critical' || alert.severity === 'warning') {
            this.alertService.sendAlertEmail(alert.id).subscribe({
              next: () => console.log(`[FinSight] Email sent for ${alert.severity} alert #${alert.id}`),
              error: (err) => console.error(`[FinSight] Failed to send email for alert #${alert.id}`, err)
            });
          }
        }
      });

      if (hasNew) {
        this.saveSeenAlertIds();
        this.refreshAlertsSubject.next();
      }
    });
  }

  public stopPolling(): void {
    if (this.pollingSub) {
      this.pollingSub.unsubscribe();
      this.pollingSub = undefined;
    }
  }

  ngOnDestroy(): void {
    this.stopPolling();
  }
}
