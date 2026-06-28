import { Component, Input } from '@angular/core';

@Component({
  selector: 'app-cfo-explanation',
  templateUrl: './cfo-explanation.component.html',
  styleUrls: ['./cfo-explanation.component.css'],
})
export class CfoExplanationComponent {
  @Input() text = '';

  private normalize(text: string): string {
    return text
      .replace(/\*\*(.*?)\*\*/g, '$1')
      .replace(/\*(.*?)\*/g, '$1')
      .replace(/\r?\n/g, '\n');
  }

  get paragraphs(): string[] {
    const normalized = this.normalize(this.text || '');
    if (!normalized) {
      return [];
    }

    return normalized
      .split(/\r?\n\s*\r?\n/)
      .map((paragraph) => paragraph.trim())
      .filter((paragraph) => paragraph.length > 0);
  }
}
