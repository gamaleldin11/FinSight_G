import { Injectable } from "@angular/core";
import * as signalR from "@microsoft/signalr";
import { Subject } from "rxjs";
import { environment } from "../../environments/environment";

@Injectable({
  providedIn: "root",
})
export class SignalrService {
  private hubConnection: signalR.HubConnection | undefined;
  private isStarting = false;
  private connectionStarted = false;

  // Observables for components to subscribe to
  private forecastUpdateSource = new Subject<{
    forecastId: number;
    companyId: number;
  }>();
  forecastUpdate$ = this.forecastUpdateSource.asObservable();

  private alertUpdateSource = new Subject<{ companyId: number }>();
  alertUpdate$ = this.alertUpdateSource.asObservable();

  constructor() {}

  public startConnection(): void {
    if (this.connectionStarted || this.isStarting) {
      return;
    }

    this.isStarting = true;

    // Determine the base URL from the environment (defaulting to empty string for relative paths if proxy is used)
    const baseUrl = environment.apiUrl
      ? environment.apiUrl.replace("/api", "")
      : "";

    this.hubConnection = new signalR.HubConnectionBuilder()
      .withUrl(`${baseUrl}/hubs/finsight`, {
        // skipNegotiation: true,
        // transport: signalR.HttpTransportType.WebSockets
      })
      .withAutomaticReconnect()
      .build();

    this.addListeners();

    this.hubConnection
      .start()
      .then(() => {
        this.connectionStarted = true;
        this.isStarting = false;
        console.log("SignalR Connection started");
      })
      .catch((err) => {
        this.isStarting = false;
        console.log("Error while starting SignalR connection: " + err);
      });
  }

  private addListeners(): void {
    if (!this.hubConnection) return;

    this.hubConnection.on(
      "ReceiveForecastUpdate",
      (forecastId: number, companyId: number) => {
        console.log(`Forecast updated via SignalR for company ${companyId}`);
        this.forecastUpdateSource.next({ forecastId, companyId });
      },
    );

    this.hubConnection.on("ReceiveAlertUpdate", (companyId: number) => {
      console.log(`Alerts updated via SignalR for company ${companyId}`);
      this.alertUpdateSource.next({ companyId });
    });
  }
}
