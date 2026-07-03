import { Component, OnInit } from "@angular/core";
import { Router } from "@angular/router";
import { FormBuilder, FormGroup, Validators } from "@angular/forms";
import { finalize } from "rxjs/operators";
import { AuthService } from "../../services/auth.service";
import { NotificationService } from "../../services/notification.service";

@Component({
  selector: "app-login",
  templateUrl: "./login.component.html",
  styleUrls: [],
})
export class LoginComponent implements OnInit {
  loginForm!: FormGroup;
  error = "";
  isSubmitting = false;

  constructor(
    private fb: FormBuilder,
    private auth: AuthService,
    private router: Router,
    private notificationService: NotificationService,
  ) {}

  ngOnInit(): void {
    this.loginForm = this.fb.group({
      userName: ["", [Validators.required]],
      password: ["", [Validators.required, Validators.minLength(6)]],
    });
  }

  submit(): void {
    if (this.loginForm.invalid) {
      this.loginForm.markAllAsTouched();
      this.notificationService.warning(
        "Please enter your username and password.",
        "Login required",
      );
      return;
    }

    this.error = "";
    this.isSubmitting = true;
    this.notificationService.info("Signing you in...", "Login");

    this.auth
      .login(this.loginForm.value)
      .pipe(
        finalize(() => {
          this.isSubmitting = false;
        }),
      )
      .subscribe({
        next: () => {
          this.notificationService.success(
            "Signed in successfully.",
            "Login successful",
          );
          
          const role = this.auth.getRole();
          console.log('Logged in role:', role);

          if (role === 'Admin') {
            this.router.navigate(['/app/admin-dashboard']);
          } else {
            this.router.navigate(['/app/dashboard']);
          }
        },
        error: (err) => {
          console.error("Login error:", err);
          this.error = "User name or password is invalid.";
          this.notificationService.danger(this.error, "Login failed");
        },
      });
  }

  isFieldInvalid(fieldName: string): boolean {
    const field = this.loginForm.get(fieldName);
    return !!field && field.invalid && (field.dirty || field.touched);
  }
}
