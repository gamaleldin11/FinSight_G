import { Component, EventEmitter, Input, OnInit, Output } from '@angular/core';
import { FormArray, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { CreateScenarioEventDto } from '../../../Models/scenario.model';

interface InvestorOption {
  form: FormGroup;
  isActive: boolean;
}

@Component({
  selector: 'app-investor-form',
  templateUrl: './investor-form.component.html',
  styleUrls: ['./investor-form.component.css']
})
export class InvestorFormComponent implements OnInit {
  @Input() scenarioId: string = '';
  @Output() eventsReady = new EventEmitter<CreateScenarioEventDto[]>();

  options: { form: FormGroup; isActive: boolean }[] = [];
  activeIndex = 0;

  constructor(private fb: FormBuilder) {}

  ngOnInit(): void {
    this.addOption();
  }

  addOption(): void {
    const form = this.fb.group({
      label: ['', [Validators.required, Validators.maxLength(200)]],
      amount: [null, [Validators.required, Validators.min(1)]],
      investmentType: ['InvestmentEquity'],
      closeDate: ['', Validators.required],
      interestRate: [null],
      closingCost: [null]
    });
    this.options.push({ form, isActive: this.options.length === 0 });
    if (this.options.length === 1) this.activeIndex = 0;
  }

  removeOption(i: number): void {
    this.options.splice(i, 1);
    if (this.activeIndex >= this.options.length) this.activeIndex = this.options.length - 1;
  }

  setActive(i: number): void {
    this.activeIndex = i;
  }

  isDebt(i: number): boolean {
    return this.options[i]?.form.value.investmentType === 'InvestmentDebt';
  }

  submit(): void {
    const anyInvalid = this.options.some(o => o.form.invalid);
    if (anyInvalid) {
      this.options.forEach(o => o.form.markAllAsTouched());
      return;
    }

    const groupKey = `investor-${this.scenarioId || Date.now()}`;

    const events: CreateScenarioEventDto[] = this.options.map((opt, i) => {
      const v = opt.form.value;
      return {
        eventType: v.investmentType,
        label: v.label,
        startDate: v.closeDate,
        oneTimeAmount: v.amount + (v.closingCost ?? 0),
        recurringAmount: this.isDebt(i) && v.interestRate
          ? -(v.amount * v.interestRate / 100 / 12)
          : undefined,
        groupKey,
        isActive: (i === this.activeIndex)
      } as any;
    });

    this.eventsReady.emit(events);
  }
}
