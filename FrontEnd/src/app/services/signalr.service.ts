import { Injectable } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import { Subject } from 'rxjs';
import { environment } from '../../environments/environment';

@Injectable({
  providedIn: 'root'
})
export class SignalrService {
  private hubConnection: signalR.HubConnection | undefined;

  // Observables for components to subscribe to
  private forecastUpdateSource = new Subject<{ forecastId: number, companyId: number }>();
  forecastUpdate$ = this.forecastUpdateSource.asObservable();

  private alertUpdateSource = new Subject<{ companyId: number }>();
  alertUpdate$ = this.alertUpdateSource.asObservable();

  constructor() { }

  public startConnection = () => {
    // Determine the base URL from the environment (defaulting to empty string for relative paths if proxy is used)
    const baseUrl = environment.apiUrl ? environment.apiUrl.replace('/api', '') : '';
    
    this.hubConnection = new signalR.HubConnectionBuilder()
      .withUrl(`${baseUrl}/hubs/finsight`, {
        // skipNegotiation: true,
        // transport: signalR.HttpTransportType.WebSockets
      })
      .withAutomaticReconnect()
      .build();

    this.hubConnection
      .start()
      .then(() => console.log('SignalR Connection started'))
      .catch(err => console.log('Error while starting SignalR connection: ' + err));

    this.addListeners();
  }

  private addListeners = () => {
    if (!this.hubConnection) return;

    this.hubConnection.on('ReceiveForecastUpdate', (forecastId: number, companyId: number) => {
      console.log(`Forecast updated via SignalR for company ${companyId}`);
      this.forecastUpdateSource.next({ forecastId, companyId });
    });

    this.hubConnection.on('ReceiveAlertUpdate', (companyId: number) => {
      console.log(`Alerts updated via SignalR for company ${companyId}`);
      this.alertUpdateSource.next({ companyId });
    });
  }
}
