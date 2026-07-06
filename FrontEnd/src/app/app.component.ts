import { Component, OnInit } from '@angular/core';
import { AlertNotificationService } from './services/alert-notification.service';

@Component({
  selector: 'app-root',
  templateUrl: './app.component.html',
  styleUrls: ['./app.component.css']
})
export class AppComponent implements OnInit {
  constructor(private alertNotificationService: AlertNotificationService) {}

  ngOnInit(): void {}
}
