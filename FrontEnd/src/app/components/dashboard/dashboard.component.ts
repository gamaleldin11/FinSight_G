import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../services/auth.service';
import { DashboardStateService } from '../../services/dashboard-state.service';

@Component({
  selector: 'app-dashboard',
  templateUrl: './dashboard.component.html',
  styleUrls: ['./dashboard.component.css']
})
export class DashboardComponent implements OnInit {

  constructor(
    public state: DashboardStateService,
    private auth: AuthService,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.state.loadAll();
  }

  generateForecast(): void {
    this.state.generateForecast();
  }

  advanceTime(): void {
    this.state.advanceTime();
  }

  logout(): void {
    this.auth.logout();
    this.router.navigate(['/login']);
  }
}
