import {
  Component,
  ChangeDetectionStrategy,
  ChangeDetectorRef,
  OnInit,
  OnDestroy,
} from "@angular/core";
import { Subscription } from "rxjs";
import { Alert } from "../../Models/alert.model";
import { AlertService } from "../../services/alert.service";
import { NotificationService } from "../../services/notification.service";
import { AlertNotificationService } from "../../services/alert-notification.service";
import { SignalrService } from "../../services/signalr.service";

@Component({
  selector: "app-alerts-page",
  templateUrl: "./alerts-page.html",
  styleUrls: ["./alerts-page.css"],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AlertsPageComponent implements OnInit, OnDestroy {
  alerts: Alert[] = [];
  loading = false;
  private refreshSub?: Subscription;
  private signalRSub?: Subscription;

  // default
  theme: "dark" | "light" = "dark";

  constructor(
    private alertService: AlertService,
    private notificationService: NotificationService,
    private alertNotificationService: AlertNotificationService,
    private signalR: SignalrService,
    private cdr: ChangeDetectorRef,
  ) {}

  ngOnInit(): void {
    this.detectTheme();
    this.loadAlerts();

    this.refreshSub = this.alertNotificationService.refreshAlerts$.subscribe(() => {
      this.loadAlerts();
    });

    this.signalR.startConnection();
    this.signalRSub = this.signalR.alertUpdate$.subscribe(() => {
      this.loadAlerts();
    });
  }

  ngOnDestroy(): void {
    if (this.refreshSub) {
      this.refreshSub.unsubscribe();
    }
    if (this.signalRSub) {
      this.signalRSub.unsubscribe();
    }
  }

  private detectTheme(): void {
    const shell = document.querySelector(".dashboard-shell");
    if (shell?.classList.contains("theme-light")) {
      this.theme = "light";
    } else {
      this.theme = "dark";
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
        console.error("Failed to load alerts", err);
        this.loading = false;
        this.cdr.markForCheck();
      },
    });
  }

  onMarkAsRead(alert: Alert): void {
    if (alert.isRead) return;

    this.alertService.markAsRead(alert.id).subscribe({
      next: () => {
        this.alerts = this.alerts.map((a) =>
          a.id === alert.id ? { ...a, isRead: true } : a,
        );
        this.notificationService.success(
          `Marking alert ${alert.id} as read`,
          "Alert Dismissed",
        );
        this.cdr.markForCheck();
      },
      error: (err) => {
        console.error("Failed to mark alert as read", err);
        this.notificationService.danger(
          "Unable to dismiss the alert. Please try again.",
          "Dismiss Failed",
        );
      },
    });
  }

  onApplyRecommendation(alert: Alert): void {
    this.alertService.applyRecommendation(alert.id).subscribe({
      next: () => {
        this.notificationService.success(
          "Recommendation applied successfully.",
          "Recommendation Applied",
        );
      },
      error: (err) => {
        console.error("Failed to apply recommendation", err);
        this.notificationService.danger(
          "Failed to apply the recommendation. Please try again.",
          "Action Failed",
        );
      },
    });
  }
}
