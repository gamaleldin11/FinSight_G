import { Component } from '@angular/core';
import { ThemeService, AppTheme } from '../../services/theme.service';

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

  constructor(private themeService: ThemeService) {}

  get currentTheme(): AppTheme {
    return this.themeService.currentTheme;
  }

  toggleTheme(): void {
    this.themeService.toggleTheme();
  }
}