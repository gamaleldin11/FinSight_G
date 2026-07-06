import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { finalize } from 'rxjs/operators';
import { TeamService, Accountant } from '../../services/team.service';
import { NotificationService } from '../../services/notification.service';

@Component({
  selector: 'app-team',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  template: `
  <div class="team-page">
    <div class="page-header">
      <h2>Team &amp; Accountants</h2>
      <p>Assign accountants to your company. They can upload invoices/CSVs, view the dashboard
         and forecasts, and use the AI assistant — but cannot run forecasts, scenarios, or manage the team.</p>
    </div>

    <div class="cards">
      <!-- Provision a new accountant -->
      <div class="card">
        <h3>Add a new accountant</h3>
        <form [formGroup]="provisionForm" (ngSubmit)="provision()">
          <label>Full name</label>
          <input type="text" formControlName="fullName" placeholder="Jane Doe" />
          <label>Email</label>
          <input type="email" formControlName="email" placeholder="jane@company.com" />
          <label>Temporary password</label>
          <input type="text" formControlName="password" placeholder="At least 8 characters" />
          <button type="submit" [disabled]="provisionForm.invalid || busy">Create accountant</button>
        </form>
      </div>

      <!-- Invite an existing accountant -->
      <div class="card">
        <h3>Invite an existing accountant</h3>
        <p class="muted">They must already have registered as an Accountant and not be assigned to a company yet.</p>
        <form [formGroup]="inviteForm" (ngSubmit)="invite()">
          <label>Email</label>
          <input type="email" formControlName="email" placeholder="existing@accountant.com" />
          <button type="submit" [disabled]="inviteForm.invalid || busy">Link accountant</button>
        </form>
      </div>
    </div>

    <!-- Current accountants -->
    <div class="card list-card">
      <h3>Current accountants ({{ accountants.length }})</h3>
      <p *ngIf="accountants.length === 0" class="muted">No accountants assigned yet.</p>
      <table *ngIf="accountants.length > 0">
        <thead><tr><th>Name</th><th>Email</th><th>Username</th><th></th></tr></thead>
        <tbody>
          <tr *ngFor="let a of accountants">
            <td>{{ a.fullName }}</td>
            <td>{{ a.email }}</td>
            <td>{{ a.userName }}</td>
            <td><button class="danger" (click)="remove(a)" [disabled]="busy">Remove</button></td>
          </tr>
        </tbody>
      </table>
    </div>
  </div>
  `,
  styles: [`
    .team-page { padding: 1.5rem; max-width: 1000px; }
    .page-header h2 { margin: 0 0 .25rem; color: var(--text-primary); }
    .page-header p { color: var(--text-secondary); margin: 0 0 1.5rem; max-width: 720px; }
    .cards { display: grid; grid-template-columns: 1fr 1fr; gap: 1rem; margin-bottom: 1rem; }
    @media (max-width: 800px) { .cards { grid-template-columns: 1fr; } }
    .card { background: var(--bg-surface); border: 1px solid var(--border-color); border-radius: var(--border-radius-md);
            padding: 1.25rem; box-shadow: var(--card-shadow); }
    .card h3 { margin: 0 0 .75rem; color: var(--text-primary); }
    .muted { color: var(--text-muted); font-size: .85rem; }
    label { display: block; margin: .5rem 0 .25rem; font-size: .85rem; color: var(--text-secondary); }
    input { width: 100%; padding: .55rem .7rem; border-radius: var(--border-radius-sm); border: 1px solid var(--border-color);
            background: var(--bg-surface-2); color: var(--text-primary); box-sizing: border-box; }
    input::placeholder { color: var(--text-muted); }
    input:focus { outline: none; border-color: var(--accent); }
    button { margin-top: 1rem; padding: .55rem 1rem; border: none; border-radius: var(--border-radius-sm); cursor: pointer;
             background: var(--accent); color: #fff; font-weight: 600; }
    button:disabled { opacity: .5; cursor: not-allowed; }
    button.danger { background: transparent; color: var(--danger); border: 1px solid var(--danger); margin: 0; padding: .35rem .7rem; }
    table { width: 100%; border-collapse: collapse; margin-top: .5rem; }
    th, td { text-align: left; padding: .5rem .4rem; border-bottom: 1px solid var(--border-color); color: var(--text-primary); }
    th { color: var(--text-secondary); font-weight: 600; }
  `]
})
export class TeamComponent implements OnInit {
  accountants: Accountant[] = [];
  busy = false;

  provisionForm!: FormGroup;
  inviteForm!: FormGroup;

  constructor(
    private fb: FormBuilder,
    private teamService: TeamService,
    private notify: NotificationService
  ) {}

  ngOnInit(): void {
    this.provisionForm = this.fb.group({
      fullName: ['', Validators.required],
      email: ['', [Validators.required, Validators.email]],
      password: ['', [Validators.required, Validators.minLength(8)]]
    });
    this.inviteForm = this.fb.group({
      email: ['', [Validators.required, Validators.email]]
    });
    this.load();
  }

  load(): void {
    this.teamService.getAccountants().subscribe({
      next: (list) => (this.accountants = list),
      error: () => this.notify.danger('Failed to load accountants.')
    });
  }

  provision(): void {
    if (this.provisionForm.invalid) return;
    this.busy = true;
    this.teamService.provisionAccountant(this.provisionForm.value)
      .pipe(finalize(() => (this.busy = false)))
      .subscribe({
        next: () => { this.notify.success('Accountant created.'); this.provisionForm.reset(); this.load(); },
        error: (e) => this.notify.danger(e?.error?.message || 'Could not create the accountant.')
      });
  }

  invite(): void {
    if (this.inviteForm.invalid) return;
    this.busy = true;
    this.teamService.inviteAccountant(this.inviteForm.value.email)
      .pipe(finalize(() => (this.busy = false)))
      .subscribe({
        next: () => { this.notify.success('Accountant linked to your company.'); this.inviteForm.reset(); this.load(); },
        error: (e) => this.notify.danger(e?.error?.message || 'Could not link that accountant.')
      });
  }

  remove(a: Accountant): void {
    this.busy = true;
    this.teamService.removeAccountant(a.id)
      .pipe(finalize(() => (this.busy = false)))
      .subscribe({
        next: () => { this.notify.success('Accountant removed.'); this.load(); },
        error: () => this.notify.danger('Could not remove that accountant.')
      });
  }
}
