import { Component, EventEmitter, Input, OnInit, Output } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { CreateScenarioEventDto } from '../../../Models/scenario.model';

@Component({
  selector: 'app-hire-form',
  templateUrl: './hire-form.component.html',
  styleUrls: ['./hire-form.component.css']
})
export class HireFormComponent implements OnInit {
  @Output() eventsReady = new EventEmitter<CreateScenarioEventDto[]>();

  form!: FormGroup;

  constructor(private fb: FormBuilder) {}

  ngOnInit(): void {
    this.form = this.fb.group({
      label: ['New Hire', [Validators.required, Validators.maxLength(200)]],
      startDate: ['', Validators.required],
      annualSalary: [60000, [Validators.required, Validators.min(1)]],
      burdenPct: [1.3, [Validators.required, Validators.min(1)]],
      oneTimeCost: [null],
      endDate: [null]
    });
  }

  submit(): void {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    const v = this.form.value;
    const monthlyRecurring = -((v.annualSalary * v.burdenPct) / 12);

    const events: CreateScenarioEventDto[] = [{
      eventType: 'Hire',
      label: v.label,
      startDate: v.startDate,
      endDate: v.endDate ?? undefined,
      oneTimeAmount: v.oneTimeCost ?? undefined,
      recurringAmount: monthlyRecurring
    }];

    this.eventsReady.emit(events);
  }
}
