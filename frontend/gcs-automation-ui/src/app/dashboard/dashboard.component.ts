import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiClientService } from '../core/services/api-client.service';
import { StatusBadgeComponent } from '../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [RouterLink, StatusBadgeComponent],
  template: `
    <div class="dashboard-grid">
      <section class="hero-card">
        <div>
          <p class="eyebrow">WERCS UL Internal Operations</p>
          <h2>GCS Automation Control Center</h2>
          <p class="subtitle">
            Human-supervised workflow orchestration from ticket &amp; Excel tracker ingestion through
            Customer Studio pre-checks, template backups, Subformat resync, and Rule Group resync.
          </p>
        </div>
        <div class="hero-actions">
          <a class="primary-btn" routerLink="/update-jobs">Open Update Jobs</a>
          <a class="secondary-btn" routerLink="/tracker-management">Excel Tracker Workspace</a>
        </div>
      </section>

      <section class="metrics-row">
        <article class="metric-card">
          <span class="metric-label">Current Foundation Phase</span>
          <strong class="metric-value">Phase 1</strong>
          <app-status-badge label="Architecture & DB Ready" tone="success" />
        </article>
        <article class="metric-card">
          <span class="metric-label">Backend API Status</span>
          <strong class="metric-value">{{ apiStatus() }}</strong>
          <app-status-badge [label]="apiToneLabel()" [tone]="apiTone()" />
        </article>
        <article class="metric-card">
          <span class="metric-label">Demo Scope Target</span>
          <strong class="metric-value">Rule Group Resync</strong>
          <app-status-badge label="Human Gates Enforced" tone="info" />
        </article>
        <article class="metric-card">
          <span class="metric-label">Japan Policy</span>
          <strong class="metric-value">Isolated Gate</strong>
          <app-status-badge label="No Auto Standard Resync" tone="warning" />
        </article>
      </section>
    </div>
  `,
  styles: `
    .dashboard-grid {
      display: grid;
      gap: 1.5rem;
    }
    .hero-card {
      background: linear-gradient(135deg, #0f172a 0%, #1e3a8a 100%);
      color: #f8fafc;
      border-radius: 14px;
      padding: 1.75rem;
      display: flex;
      flex-wrap: wrap;
      justify-content: space-between;
      align-items: center;
      gap: 1.5rem;
    }
    .eyebrow {
      margin: 0 0 0.35rem;
      font-size: 0.75rem;
      text-transform: uppercase;
      letter-spacing: 0.08em;
      color: #93c5fd;
    }
    h2 {
      margin: 0 0 0.5rem;
      font-size: 1.65rem;
    }
    .subtitle {
      margin: 0;
      max-width: 68ch;
      color: #cbd5e1;
      line-height: 1.55;
    }
    .hero-actions {
      display: flex;
      gap: 0.75rem;
      flex-wrap: wrap;
    }
    .primary-btn,
    .secondary-btn {
      padding: 0.65rem 1rem;
      border-radius: 8px;
      text-decoration: none;
      font-weight: 600;
      font-size: 0.9rem;
    }
    .primary-btn {
      background: #38bdf8;
      color: #0f172a;
    }
    .secondary-btn {
      background: rgba(255, 255, 255, 0.12);
      color: #f8fafc;
      border: 1px solid rgba(255, 255, 255, 0.25);
    }
    .metrics-row {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(220px, 1fr));
      gap: 1rem;
    }
    .metric-card {
      background: #ffffff;
      border: 1px solid #cbd5e1;
      border-radius: 12px;
      padding: 1.25rem;
      display: flex;
      flex-direction: column;
      gap: 0.6rem;
      align-items: flex-start;
    }
    .metric-label {
      font-size: 0.8rem;
      color: #475569;
      font-weight: 600;
    }
    .metric-value {
      font-size: 1.25rem;
      color: #0f172a;
    }
  `,
})
export class DashboardComponent implements OnInit {
  private readonly api = inject(ApiClientService);

  readonly apiStatus = signal('Standalone Preview');
  readonly apiToneLabel = signal('Connect WebApi in Phase 2');
  readonly apiTone = signal<'info' | 'success' | 'warning'>('info');

  ngOnInit(): void {
    this.api.getHealth().subscribe({
      next: (health) => {
        this.apiStatus.set(health.status);
        this.apiToneLabel.set(health.service);
        this.apiTone.set('success');
      },
      error: () => {
        this.apiStatus.set('API Offline');
        this.apiToneLabel.set('Start GcsAutomation.WebApi');
        this.apiTone.set('warning');
      },
    });
  }
}
