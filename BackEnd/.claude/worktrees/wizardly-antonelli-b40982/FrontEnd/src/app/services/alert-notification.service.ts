import { Injectable, OnDestroy } from "@angular/core";
import { Subscription, catchError, filter, of, Subject, switchMap } from "rxjs";
import { AlertService } from "./alert.service";
import { AuthService } from "./auth.service";
import { NotificationService } from "./notification.service";
import { Alert } from "../Models/alert.model";
import { SignalrService } from "./signalr.service";

@Injectable({
  providedIn: "root",
})
export class AlertNotificationService implements OnDestroy {
  private alertUpdateSub?: Subscription;
  private seenAlertIds = new Set<number>();
  private readonly refreshAlertsSubject = new Subject<void>();
  public readonly refreshAlerts$ = this.refreshAlertsSubject.asObservable();

  constructor(
    private alertService: AlertService,
    private authService: AuthService,
    private notificationService: NotificationService,
    private signalRService: SignalrService,
  ) {
    this.loadSeenAlertIds();
    this.startListening();
  }

  private loadSeenAlertIds(): void {
    try {
      const stored = sessionStorage.getItem("seen_alert_ids");
      if (stored) {
        const ids: number[] = JSON.parse(stored);
        ids.forEach((id) => this.seenAlertIds.add(id));
      }
    } catch (e) {
      console.error("Failed to parse seen alert IDs from session storage", e);
    }
  }

  private saveSeenAlertIds(): void {
    try {
      sessionStorage.setItem(
        "seen_alert_ids",
        JSON.stringify(Array.from(this.seenAlertIds)),
      );
    } catch (e) {
      console.error("Failed to save seen alert IDs to session storage", e);
    }
  }

  public startListening(): void {
    if (this.alertUpdateSub) return;

    this.signalRService.startConnection();

    this.alertUpdateSub = this.signalRService.alertUpdate$
      .pipe(
        filter(() => this.authService.isAuthenticated),
        switchMap(() =>
          this.alertService.getUnreadAlerts().pipe(
            catchError((err) => {
              console.error(
                "Failed to fetch unread alerts from SignalR update",
                err,
              );
              return of([] as Alert[]);
            }),
          ),
        ),
      )
      .subscribe((unreadAlerts) => {
        let hasNew = false;
        unreadAlerts.forEach((alert) => {
          if (!this.seenAlertIds.has(alert.id)) {
            this.seenAlertIds.add(alert.id);
            hasNew = true;

            const title =
              alert.severity === "critical"
                ? "Critical CFO Alert"
                : alert.severity === "warning"
                  ? "CFO Warning"
                  : "CFO Information";

            if (alert.severity === "critical") {
              this.notificationService.danger(alert.message, title);
            } else if (alert.severity === "warning") {
              this.notificationService.warning(alert.message, title);
            } else {
              this.notificationService.info(alert.message, title);
            }

            if (alert.severity === "critical" || alert.severity === "warning") {
              this.alertService.sendAlertEmail(alert.id).subscribe({
                next: () =>
                  console.log(
                    `[FinSight] Email sent for ${alert.severity} alert #${alert.id}`,
                  ),
                error: (err) =>
                  console.error(
                    `[FinSight] Failed to send email for alert #${alert.id}`,
                    err,
                  ),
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

  public stopListening(): void {
    if (this.alertUpdateSub) {
      this.alertUpdateSub.unsubscribe();
      this.alertUpdateSub = undefined;
    }
  }

  ngOnDestroy(): void {
    this.stopListening();
  }
}
