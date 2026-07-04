import { Component, OnInit } from '@angular/core';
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
export class SidebarComponent implements OnInit {

  role = '';

  menuItems: SidebarItem[] = [];

  constructor(
    private themeService: ThemeService,
    private authService: AuthService,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.role = this.authService.getRole();

    if (this.role === 'Admin') {
      this.menuItems = this.adminMenu;
    } else if (this.role === 'Accountant') {
      this.menuItems = this.accountantMenu;
    } else {
      this.menuItems = this.ownerMenu;
    }
  }

  // =========================
  // OWNER MENU (full access)
  // =========================

  ownerMenu: SidebarItem[] = [
    { label: 'CFO Dashboard', route: '/app/dashboard', icon: 'grid' },
    { label: 'Alerts', route: '/app/alerts', icon: 'bell' },
    { label: 'Invoices & Bills', route: '/app/invoices', icon: 'document' },
    { label: 'Scenario Simulator', route: '/app/scenarios', icon: 'sparkles' },
    { label: 'Dataset Viewer', route: '/app/dataset', icon: 'upload' },
    { label: 'Data Upload', route: '/app/upload', icon: 'upload' },
    { label: 'AI Assistant', route: '/app/assistant', icon: 'sparkles' },
    { label: 'Team', route: '/app/team', icon: 'grid' },
    { label: 'Support', route: '/app/support', icon: 'support' }
  ];

  // =========================
  // ACCOUNTANT MENU (no scenarios, no team management)
  // =========================

  accountantMenu: SidebarItem[] = [
    { label: 'CFO Dashboard', route: '/app/dashboard', icon: 'grid' },
    { label: 'Alerts', route: '/app/alerts', icon: 'bell' },
    { label: 'Invoices & Bills', route: '/app/invoices', icon: 'document' },
    { label: 'Dataset Viewer', route: '/app/dataset', icon: 'upload' },
    { label: 'Data Upload', route: '/app/upload', icon: 'upload' },
    { label: 'AI Assistant', route: '/app/assistant', icon: 'sparkles' },
    { label: 'Support', route: '/app/support', icon: 'support' }
  ];

  // =========================
  // ADMIN MENU
  // =========================

  adminMenu: SidebarItem[] = [
    {
      label: 'Admin Dashboard',
      route: '/app/admin-dashboard',
      icon: 'grid'
    },
    {
      label: 'Companies',
      route: '/app/companies',
      icon: 'upload'
    },
    {
      label: 'Users',
      route: '/app/users',
      icon: 'upload'
    },
    {
      label: 'Support Tickets',
      route: '/app/admin-support',
      icon: 'support'
    }
    /*,
    {
      label: 'Reports',
      route: '/app/reports',
      icon: 'grid'
    }*/
  ];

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

