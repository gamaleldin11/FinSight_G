import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { ForecastService, ForecastSummary } from '../../services/forecast.service';
import { AuthService } from '../../services/auth.service';

@Component({
  selector: 'app-dashboard',
  templateUrl: './dashboard.component.html',
  styleUrls: ['./dashboard.component.css']
})
export class DashboardComponent implements OnInit {
  forecast: ForecastSummary | null = null;
  error = '';
  isLoading = true;
  isGenerating = false;

  constructor(
    private forecastService: ForecastService,
    private auth: AuthService,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.loadForecast();
  }

  loadForecast(): void {
    this.error = '';
    this.isLoading = true;
    this.forecastService.getLatestForecast().subscribe({
      next: (forecast) => (this.forecast = forecast),
      error: () => {
        this.error = 'Forecast data is not available yet.';
      },
      complete: () => (this.isLoading = false)
    });
  }

  generateForecast(): void {
    this.error = '';
    this.isGenerating = true;

    this.forecastService.generateForecast().subscribe({
      next: (forecast) => (this.forecast = forecast),
      error: () => {
        this.error = 'Forecast could not be generated right now.';
      },
      complete: () => {
        this.isGenerating = false;
      }
    });
  }

  logout(): void {
    this.auth.logout();
    this.router.navigate(['/login']);
  }
}
