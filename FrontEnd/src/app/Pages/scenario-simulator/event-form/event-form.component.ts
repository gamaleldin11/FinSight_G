import { Component, EventEmitter, OnInit, Output } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { CreateScenarioEventDto } from '../../../Models/scenario.model';

@Component({
    selector: 'app-event-form',
    templateUrl: './event-form.component.html',
    styleUrls: ['./event-form.component.css']
})
export class EventFormComponent implements OnInit {
    @Output() eventsReady = new EventEmitter<CreateScenarioEventDto[]>();

    form!: FormGroup;

    constructor(private fb: FormBuilder) { }

    ngOnInit(): void {
        this.form = this.fb.group({
            label: ['', [Validators.required, Validators.maxLength(200)]],
            startDate: ['', Validators.required],
            oneTimeCost: [null],
            hasRecurring: [false],
            recurringAmount: [null],
            growthPct: [null],
            endDate: [null]
        });
    }

    get hasRecurring(): boolean {
        return !!this.form.get('hasRecurring')?.value;
    }

    submit(): void {
        if (this.form.invalid) { this.form.markAllAsTouched(); return; }
        const v = this.form.value;

        const events: CreateScenarioEventDto[] = [{
            eventType: 'Event',
            label: v.label,
            startDate: v.startDate,
            oneTimeAmount: v.oneTimeCost ?? undefined,
            recurringAmount: v.hasRecurring ? (v.recurringAmount ?? undefined) : undefined,
            recurringGrowthPct: v.hasRecurring ? (v.growthPct ?? undefined) : undefined,
            endDate: v.hasRecurring ? (v.endDate ?? undefined) : undefined
        }];

        this.eventsReady.emit(events);
    }
}
