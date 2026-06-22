import { Component } from '@angular/core';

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
   { label: 'Data Upload', route: '/app/upload', icon: 'upload' },
    { label: 'AI Assistant', route: '/app/assistant', icon: 'sparkles' }
  ];
}