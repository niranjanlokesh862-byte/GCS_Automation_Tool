import { Component, input } from '@angular/core';

@Component({
  selector: 'app-status-badge',
  standalone: true,
  template: `<span class="badge" [attr.data-tone]="tone()">{{ label() }}</span>`,
  styles: `
    .badge {
      display: inline-flex;
      align-items: center;
      padding: 0.2rem 0.6rem;
      border-radius: 999px;
      font-size: 0.75rem;
      font-weight: 600;
      letter-spacing: 0.02em;
      background: #e2e8f0;
      color: #1e293b;
    }
    .badge[data-tone='success'] { background: #dcfce7; color: #166534; }
    .badge[data-tone='warning'] { background: #fef3c7; color: #92400e; }
    .badge[data-tone='danger'] { background: #fee2e2; color: #991b1b; }
    .badge[data-tone='info'] { background: #dbeafe; color: #1e40af; }
  `,
})
export class StatusBadgeComponent {
  readonly label = input.required<string>();
  readonly tone = input<'neutral' | 'info' | 'success' | 'warning' | 'danger'>('neutral');
}
