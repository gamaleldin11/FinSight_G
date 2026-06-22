import { Component, OnInit } from '@angular/core';
import { AuthService } from '../../services/auth.service';

@Component({
  selector: 'app-header',
  templateUrl: './header.html',
  styleUrls: ['./header.css']
})
export class HeaderComponent implements OnInit {
  userProfile: any;

  currency: string = 'USD';
  dateText: string = '';

  constructor(private authService: AuthService) {}

  ngOnInit(): void {
    this.dateText = new Date().toLocaleDateString('en-US', {
      weekday: 'long',
      month: 'long',
      day: 'numeric',
      year: 'numeric'
    });

    this.authService.getProfile().subscribe({
      next: (res) => {
        this.userProfile = res;
      },
      error: (err) => {
        console.error('Failed to load profile', err);
      }
    });
  }
}