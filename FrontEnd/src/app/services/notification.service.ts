import { Injectable } from "@angular/core";
import { Subject } from "rxjs";

export type NotificationSeverity = "success" | "info" | "warning" | "danger";

export interface NotificationPayload {
  id?: string;
  title: string;
  message: string;
  severity: NotificationSeverity;
  autoDismissMs?: number;
}

@Injectable({
  providedIn: "root",
})
export class NotificationService {
  private readonly notificationSubject = new Subject<NotificationPayload>();
  public readonly notifications$ = this.notificationSubject.asObservable();

  notify(payload: NotificationPayload): void {
    const notification = {
      id: payload.id ?? `${Date.now()}-${Math.random().toString(36).slice(2)}`,
      autoDismissMs: payload.autoDismissMs ?? 6000,
      ...payload,
    };

    this.notificationSubject.next(notification);
  }

  info(message: string, title = "Info"): void {
    this.notify({ title, message, severity: "info" });
  }

  success(message: string, title = "Success"): void {
    this.notify({ title, message, severity: "success" });
  }

  warning(message: string, title = "Warning"): void {
    this.notify({ title, message, severity: "warning" });
  }

  danger(message: string, title = "Alert"): void {
    this.notify({ title, message, severity: "danger" });
  }
}
