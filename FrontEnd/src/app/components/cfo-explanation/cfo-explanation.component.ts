import { Component, Input } from '@angular/core';

@Component({
  selector: 'app-cfo-explanation',
  templateUrl: './cfo-explanation.component.html',
  styleUrls: ['./cfo-explanation.component.css'],
})
export class CfoExplanationComponent {
  @Input() text = '';

  get isPending(): boolean {
    return this.text === 'Pending LangFlow Orchestration...';
  }

  private normalize(text: string): string {
    return text
      .replace(/\*\*(.*?)\*\*/g, '$1')
      .replace(/\*(.*?)\*/g, '$1')
      .replace(/\$/g, 'EGP ')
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
