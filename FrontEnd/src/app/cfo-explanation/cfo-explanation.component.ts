import { Component, Input } from '@angular/core';

@Component({
  selector: 'app-cfo-explanation',
  templateUrl: './cfo-explanation.component.html',
  styleUrls: []
})
export class CfoExplanationComponent {
  @Input() text = '';
}
