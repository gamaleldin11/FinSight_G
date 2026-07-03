import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { ThemeService, AppTheme } from '../../services/theme.service';
import { AuthService } from '../../services/auth.service';

interface SidebarItem {
  label: string;
  route: string;
  icon: string;
}

@Component({
  selector: 'app-sidebar',
  templateUrl: './sidebar.html',
  styleUrls: ['./sidebar.css']
})
export class SidebarComponent {
  menuItems: SidebarItem[] = [
    { label: 'CFO Dashboard', route: '/app/dashboard', icon: 'grid' },
    { label: 'Alerts', route: '/app/alerts', icon: 'bell' },
    { label: 'Invoices & Bills', route: '/app/invoices', icon: 'document' },
    { label: 'Scenario Simulator', route: '/app/scenarios', icon: 'sparkles' },
    { label: 'Dataset Viewer', route: '/app/dataset', icon: 'upload' },
    { label: 'Data Upload', route: '/app/upload', icon: 'upload' },
    { label: 'AI Assistant', route: '/app/assistant', icon: 'sparkles' }
  ];

  constructor(
    private themeService: ThemeService,
    private authService: AuthService,
    private router: Router
  ) {}

  get currentTheme(): AppTheme {
    return this.themeService.currentTheme;
  }

  toggleTheme(): void {
    this.themeService.toggleTheme();
  }

  logout(): void {
    this.authService.logout();
    this.router.navigate(['/login']);
  }
}