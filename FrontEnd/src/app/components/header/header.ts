import { Component, OnInit, OnDestroy } from '@angular/core';
import { AuthService } from '../../services/auth.service';
import { SignalrService } from '../../services/signalr.service';
import { Subscription } from 'rxjs';

@Component({
  selector: 'app-header',
  templateUrl: './header.html',
  styleUrls: ['./header.css']
})
export class HeaderComponent implements OnInit, OnDestroy {
  userProfile: any;
  private profileReloadSub?: Subscription;

  currency: string = 'E£';
  dateText: string = '';

  constructor(private authService: AuthService, private signalrService: SignalrService) {}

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

    this.profileReloadSub = this.signalrService.profileReload$.subscribe((email: string) => {
      if (this.userProfile && this.userProfile.email === email) {
        window.location.reload();
      }
    });
  }

  ngOnDestroy(): void {
    if (this.profileReloadSub) {
      this.profileReloadSub.unsubscribe();
    }
  }
  formatCompactCurrency(value: number): string {
    if (value === undefined || value === null) return "";
    return new Intl.NumberFormat("en-EG", {
      style: "currency",
      currency: "EGP",
      notation: "compact",
      maximumFractionDigits: 1,
    })
      .format(value)
      .replace("EGP", "E£");
  }
}