import { Component, OnInit } from '@angular/core';
import { FormBuilder, FormGroup, Validators, AbstractControl, ValidationErrors } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize } from 'rxjs/operators';
import { AuthService } from '../../services/auth.service';

@Component({
  selector: 'app-register',
  templateUrl: './register.component.html',
  styleUrls: []
})
export class RegisterComponent implements OnInit {
  registerForm!: FormGroup;
  error = '';
  success = '';
  isSubmitting = false;

  constructor(
    private fb: FormBuilder,
    private auth: AuthService,
    private router: Router
  ) { }

  ngOnInit(): void {
    this.registerForm = this.fb.group({
      fullName: ['', [Validators.required]],
      userName: ['', [Validators.required]],
      email: ['', [Validators.required, Validators.email]],
      password: ['', [Validators.required, Validators.minLength(8)]],
      confirmPassword: ['', [Validators.required]],
      role: ['Owner', [Validators.required]]
    }, { validators: this.passwordMatchValidator });
  }

  passwordMatchValidator(control: AbstractControl): ValidationErrors | null {
    const password = control.get('password');
    const confirmPassword = control.get('confirmPassword');

    if (password && confirmPassword && password.value !== confirmPassword.value) {
      confirmPassword.setErrors({ passwordMismatch: true });
      return { passwordMismatch: true };
    }
    return null;
  }

  submit(): void {
    if (this.registerForm.invalid) {
      this.registerForm.markAllAsTouched();
      return;
    }

    this.error = '';
    this.success = '';
    this.isSubmitting = true;

    // Send the values directly as expected by RegisterDTO
    const { fullName, userName, email, password, confirmPassword, role } = this.registerForm.value;

    this.auth.register({
      fullName,
      userName,
      email,
      password,
      confirmPassword,
      role
    })
      .pipe(finalize(() => {
        this.isSubmitting = false;
      }))
      .subscribe({
        next: () => {
          this.success = 'Registration successful! Redirecting to login...';
          setTimeout(() => {
            this.router.navigate(['/login']);
          }, 2000);
        },
        error: (err) => {
          console.error('Registration error:', err);
          if (err.status === 400 && err.error) {
            // if (typeof err.error === 'object') {
            //   const errors = [];
            //   for (const key in err.error) {
            //     if (Array.isArray(err.error[key])) {
            //       errors.push(...err.error[key]);
            //     } else {
            //       errors.push(err.error[key]);
            //     }
            //   }
            //   this.error = errors.join(' ') || 'Registration failed. Please check inputs.';
            // } else 
              this.error = err.error || 'Registration failed. Try a different username/email.';
            
          } else {
            this.error = 'An unexpected error occurred. Please try again.';
          }
        }
      });
  }

  isFieldInvalid(fieldName: string): boolean {
    const field = this.registerForm.get(fieldName);
    return !!field && field.invalid && (field.dirty || field.touched);
  }
}
