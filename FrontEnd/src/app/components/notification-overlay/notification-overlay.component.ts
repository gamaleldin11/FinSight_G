import { Component, OnDestroy, OnInit } from "@angular/core";
import { Subscription, timer } from "rxjs";
import {
  NotificationPayload,
  NotificationService,
} from "../../services/notification.service";

@Component({
  selector: "app-notification-overlay",
  templateUrl: "./notification-overlay.component.html",
  styleUrls: ["./notification-overlay.component.css"],
})
export class NotificationOverlayComponent implements OnInit, OnDestroy {
  notifications: NotificationPayload[] = [];
  private subscription = new Subscription();

  constructor(private notificationService: NotificationService) {}

  ngOnInit(): void {
    this.subscription.add(
      this.notificationService.notifications$.subscribe((notification) => {
        this.notifications = [notification, ...this.notifications];

        if (notification.autoDismissMs && notification.autoDismissMs > 0) {
          const remove$ = timer(notification.autoDismissMs).subscribe(() => {
            this.dismiss(notification.id!);
          });
          this.subscription.add(remove$);
        }
      }),
    );
  }

  ngOnDestroy(): void {
    this.subscription.unsubscribe();
  }

  dismiss(notificationId: string): void {
    this.notifications = this.notifications.filter(
      (item) => item.id !== notificationId,
    );
  }

  trackById(_: number, notification: NotificationPayload): string {
    return notification.id!;
  }
}
