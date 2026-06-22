import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { finalize } from 'rxjs/operators';
import { AuthService } from '../../services/auth.service';

@Component({
  selector: 'app-login',
  templateUrl: './login.component.html',
  styleUrls: []
})
export class LoginComponent {
  userName = '';
  password = '';
  error = '';
  isSubmitting = false;

  constructor(private auth: AuthService, private router: Router) {}

  submit(): void {
    this.error = '';
    this.isSubmitting = true;

    this.auth.login({
      userName: this.userName,
      password: this.password
    })
    .pipe(finalize(() => {
      this.isSubmitting = false;
    }))
    .subscribe({
      next: () => {
        this.router.navigate(['/app/dashboard']);
      },
      error: (err) => {
        console.error('Login error:', err);
        this.error = 'User name or password is invalid.';
      }
    });
  }
}