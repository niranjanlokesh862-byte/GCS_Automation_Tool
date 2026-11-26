import { Component, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { StatusBadgeComponent } from '../status-badge/status-badge.component';

@Component({
  selector: 'app-module-stage',
  standalone: true,
  imports: [StatusBadgeComponent],
  template: `
    <section class="stage-card">
      <div class="stage-header">
        <div>
          <p class="eyebrow">Module Blueprint • {{ phaseLabel }}</p>
          <h2>{{ title }}</h2>
        </div>
        <app-status-badge [label]="statusLabel" tone="info" />
      </div>
      <p class="description">{{ description }}</p>
      <div class="guardrail-box">
        <strong>Safety & Compliance Controls:</strong>
        <ul>
          <li>Zero hardcoded customer data, region codes, quarters, or Studio selectors.</li>
          <li>Every mutation requires verified Studio state and explicit employee approval.</li>
          <li>Credentials and OTPs remain strictly in volatile memory and are never persisted.</li>
        </ul>
      </div>
    </section>
  `,
  styles: `
    .stage-card {
      background: #ffffff;
      border: 1px solid #cbd5e1;
      border-radius: 12px;
      padding: 1.5rem;
      box-shadow: 0 1px 3px rgba(15, 23, 42, 0.06);
    }
    .stage-header {
      display: flex;
      justify-content: space-between;
      align-items: flex-start;
      gap: 1rem;
      margin-bottom: 1rem;
    }
    .eyebrow {
      margin: 0 0 0.25rem;
      font-size: 0.75rem;
      font-weight: 600;
      text-transform: uppercase;
      letter-spacing: 0.06em;
      color: #475569;
    }
    h2 {
      margin: 0;
      font-size: 1.35rem;
      color: #0f172a;
    }
    .description {
      margin: 0 0 1.25rem;
      color: #334155;
      line-height: 1.6;
    }
    .guardrail-box {
      background: #f8fafc;
      border-left: 4px solid #1d4ed8;
      padding: 1rem 1.25rem;
      border-radius: 6px;
      font-size: 0.9rem;
      color: #1e293b;
    }
    .guardrail-box ul {
      margin: 0.5rem 0 0;
      padding-left: 1.2rem;
    }
    .guardrail-box li + li {
      margin-top: 0.35rem;
    }
  `,
})
export class ModuleStageComponent {
  private readonly route = inject(ActivatedRoute);
  readonly title = (this.route.snapshot.data['title'] as string) ?? 'Workflow Module';
  readonly phaseLabel = (this.route.snapshot.data['phase'] as string) ?? 'Planned Phase';
  readonly statusLabel = (this.route.snapshot.data['status'] as string) ?? 'Foundation Ready';
  readonly description =
    (this.route.snapshot.data['description'] as string) ??
    'This enterprise feature module is wired into the Angular 21 shell and awaits its implementation phase.';
}
