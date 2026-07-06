import {
  Component,
  EventEmitter,
  Input,
  Output,
  ChangeDetectionStrategy
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { Alert } from '../../Models/alert.model';

@Component({
  selector: 'app-alert-card',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './alert-card.component.html',
  styleUrls: ['./alert-card.component.css'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AlertCardComponent {
  @Input({ required: true }) alert!: Alert;
  

  @Output() markAsRead = new EventEmitter<Alert>();
  @Output() applyRecommendation = new EventEmitter<Alert>();

  onMarkAsRead(): void {
    this.markAsRead.emit(this.alert);
  }

  onApplyRecommendation(): void {
    this.applyRecommendation.emit(this.alert);
  }

  get severityLabel(): string {
    return this.alert.severity.toUpperCase();
  }

  get severityClass(): string {
    return this.alert.severity.toLowerCase();
  }
}