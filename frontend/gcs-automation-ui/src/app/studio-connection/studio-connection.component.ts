import { Component, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { ApiClientService } from '../core/services/api-client.service';
import { WorkflowHubService } from '../core/services/workflow-hub.service';
import {
  StudioSessionStatus,
  StudioUrlValidationResult,
  UpdateJobSummary,
} from '../core/models/workflow.models';
import { StatusBadgeComponent } from '../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-studio-connection',
  standalone: true,
  imports: [FormsModule, StatusBadgeComponent],
  template: `
    <div class="studio-layout">
      <section class="panel">
        <div class="panel-header">
          <div>
            <p class="eyebrow">Module 5 • Allowlist Validation, Volatile Credentials &amp; Manual MFA</p>
            <h2>Customer Studio Connection</h2>
          </div>
          <div class="header-controls">
            <select [ngModel]="selectedJobId()" (ngModelChange)="onJobSelected($event)" aria-label="Select Update Job">
              <option value="">-- Select Update Job --</option>
              @for (job of jobs(); track job.id) {
                <option [value]="job.id">{{ job.jobReferenceNumber }} — {{ job.customerName }} ({{ job.status }})</option>
              }
            </select>
            <app-status-badge
              [label]="hub.connected() ? 'SignalR Live' : 'SignalR Standby'"
              [tone]="hub.connected() ? 'success' : 'neutral'"
            />
          </div>
        </div>

        <div class="security-banner">
          <strong>Credential Security Guarantee:</strong>
          Studio passwords and OTPs are never written to SQL Server, tracker workbooks, application logs,
          screenshots, or SignalR payloads. Credentials remain in short-lived encrypted volatile memory only
          and are cleared automatically when login submits, expires, or disconnects.
        </div>

        @if (feedback()) {
          <p class="feedback" [class.error]="isError()">{{ feedback() }}</p>
        }

        @if (selectedJob(); as job) {
          <div class="connection-grid">
            <div class="card">
              <h3>1. Validate Studio URL &amp; Connect</h3>
              <label>
                Target Studio URL *
                <input type="url" [(ngModel)]="studioUrl" placeholder="https://..." autocomplete="off" />
              </label>

              <div class="row-actions">
                <button type="button" class="btn-secondary" (click)="validateUrl()">
                  Verify URL Allowlist
                </button>
                @if (urlCheck(); as check) {
                  <app-status-badge
                    [label]="check.isAllowed ? 'ALLOWLISTED' : 'BLOCKED'"
                    [tone]="check.isAllowed ? 'success' : 'danger'"
                  />
                }
              </div>

              @if (urlCheck()?.rejectionReason; as reason) {
                <p class="error-note">{{ reason }}</p>
              }

              <label>
                Studio Username *
                <input type="text" [(ngModel)]="username" autocomplete="off" placeholder="Employee Studio username" />
              </label>

              <label>
                Studio Password *
                <input type="password" [(ngModel)]="password" autocomplete="new-password" placeholder="Volatile memory only" />
              </label>

              <div class="row-actions">
                <button type="button" class="btn-primary" [disabled]="!canSubmitConnect()" (click)="connect()">
                  Initialize Isolated Studio Connection
                </button>
              </div>
              <small class="muted">Current Job Status: {{ job.status }}</small>
            </div>

            <div class="card">
              <h3>2. Session Lifecycle &amp; Manual MFA Gate</h3>
              @if (session(); as s) {
                <dl class="session-details">
                  <dt>Session State</dt>
                  <dd><app-status-badge [label]="s.sessionState" [tone]="sessionTone(s.sessionState)" /></dd>
                  <dt>Target URL</dt>
                  <dd>{{ s.targetStudioUrl }}</dd>
                  <dt>MFA Required</dt>
                  <dd>{{ s.mfaRequired ? 'Yes — Manual Employee Completion Required' : 'No / Pending Check' }}</dd>
                  <dt>Started (UTC)</dt>
                  <dd>{{ s.startedAtUtc }}</dd>
                  @if (s.terminationReason) {
                    <dt>Termination Reason</dt>
                    <dd>{{ s.terminationReason }}</dd>
                  }
                </dl>

                @if (s.sessionState === 'AwaitingMfa' || s.jobStatus === 'PausedForMfa') {
                  <div class="mfa-box">
                    <strong>Manual MFA Pause Active</strong>
                    <p>Complete the MFA challenge directly in the isolated Studio session. Workflow remains paused indefinitely until you confirm.</p>
                    <input type="text" [(ngModel)]="mfaRemarks" placeholder="Optional confirmation remarks" />
                    <button type="button" class="btn-primary" (click)="confirmMfa()">
                      Confirm MFA Completed &amp; Resume
                    </button>
                  </div>
                }

                <div class="row-actions">
                  <button type="button" class="btn-danger" (click)="disconnect()">
                    Disconnect &amp; Clear Volatile Credentials
                  </button>
                </div>
              } @else {
                <p class="muted">No Studio session started for {{ job.jobReferenceNumber }} yet.</p>
              }
            </div>
          </div>
        }
      </section>
    </div>
  `,
  styles: `
    .studio-layout { display: grid; gap: 1.25rem; }
    .panel {
      background: #ffffff;
      border: 1px solid #cbd5e1;
      border-radius: 12px;
      padding: 1.25rem 1.5rem;
    }
    .panel-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      flex-wrap: wrap;
      gap: 1rem;
      margin-bottom: 1rem;
    }
    .eyebrow {
      margin: 0 0 0.2rem;
      font-size: 0.75rem;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.06em;
      color: #475569;
    }
    h2, h3 { margin: 0 0 0.5rem; color: #0f172a; }
    .header-controls { display: flex; gap: 0.75rem; align-items: center; flex-wrap: wrap; }
    select, input {
      padding: 0.48rem 0.65rem;
      border: 1px solid #cbd5e1;
      border-radius: 8px;
      font-size: 0.88rem;
      width: 100%;
    }
    select { min-width: 260px; width: auto; }
    .security-banner {
      background: #eff6ff;
      border-left: 4px solid #1d4ed8;
      padding: 0.75rem 1rem;
      border-radius: 6px;
      font-size: 0.86rem;
      color: #1e293b;
      margin-bottom: 1rem;
    }
    .connection-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(300px, 1fr));
      gap: 1rem;
    }
    .card {
      background: #f8fafc;
      border: 1px solid #e2e8f0;
      border-radius: 10px;
      padding: 1rem;
      display: flex;
      flex-direction: column;
      gap: 0.75rem;
    }
    .card label {
      display: flex;
      flex-direction: column;
      gap: 0.3rem;
      font-size: 0.85rem;
      font-weight: 600;
      color: #334155;
    }
    .row-actions { display: flex; gap: 0.6rem; align-items: center; flex-wrap: wrap; }
    .btn-primary, .btn-secondary, .btn-danger {
      border-radius: 8px;
      font-weight: 600;
      font-size: 0.86rem;
      padding: 0.5rem 0.9rem;
      cursor: pointer;
      border: none;
    }
    .btn-primary { background: #1d4ed8; color: #ffffff; }
    .btn-primary:disabled { opacity: 0.55; cursor: not-allowed; }
    .btn-secondary { background: #ffffff; border: 1px solid #cbd5e1; color: #0f172a; }
    .btn-danger { background: #dc2626; color: #ffffff; }
    .feedback { font-weight: 600; color: #166534; }
    .feedback.error, .error-note { color: #b91c1c; font-size: 0.86rem; margin: 0; }
    .session-details {
      display: grid;
      grid-template-columns: 130px 1fr;
      gap: 0.4rem 0.75rem;
      margin: 0;
      font-size: 0.86rem;
    }
    .session-details dt { font-weight: 700; color: #475569; }
    .session-details dd { margin: 0; color: #0f172a; word-break: break-word; }
    .mfa-box {
      background: #fffbeb;
      border: 1px solid #f59e0b;
      border-radius: 8px;
      padding: 0.85rem;
      display: flex;
      flex-direction: column;
      gap: 0.55rem;
    }
    .mfa-box p { margin: 0; font-size: 0.85rem; }
    .muted { color: #475569; font-size: 0.84rem; }
  `,
})
export class StudioConnectionComponent implements OnInit, OnDestroy {
  private readonly api = inject(ApiClientService);
  private readonly route = inject(ActivatedRoute);
  readonly hub = inject(WorkflowHubService);

  readonly jobs = signal<UpdateJobSummary[]>([]);
  readonly selectedJobId = signal('');
  readonly selectedJob = signal<UpdateJobSummary | null>(null);
  readonly urlCheck = signal<StudioUrlValidationResult | null>(null);
  readonly session = signal<StudioSessionStatus | null>(null);
  readonly feedback = signal('');
  readonly isError = signal(false);

  studioUrl = '';
  username = '';
  password = '';
  mfaRemarks = '';

  ngOnInit(): void {
    const queryJobId = this.route.snapshot.queryParamMap.get('jobId');
    this.api.listJobs().subscribe({
      next: (jobs) => {
        this.jobs.set(jobs);
        const initialId = queryJobId || jobs[0]?.id || '';
        if (initialId) {
          this.onJobSelected(initialId);
        }
      },
    });
  }

  ngOnDestroy(): void {
    this.hub.disconnect();
  }

  onJobSelected(jobId: string): void {
    this.selectedJobId.set(jobId);
    const job = this.jobs().find((j) => j.id === jobId) ?? null;
    this.selectedJob.set(job);
    this.urlCheck.set(null);
    this.feedback.set('');

    if (job) {
      this.studioUrl = job.studioUrl;
      this.hub.connect(job.id);
      this.api.getStudioSessionStatus(job.id).subscribe({
        next: (s) => this.session.set(s),
        error: () => this.session.set(null),
      });
    } else {
      this.session.set(null);
      this.hub.disconnect();
    }
  }

  canSubmitConnect(): boolean {
    return (
      Boolean(this.selectedJobId()) &&
      this.studioUrl.trim().length > 0 &&
      this.username.trim().length > 0 &&
      this.password.length > 0
    );
  }

  validateUrl(): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;
    this.api.validateStudioUrl(jobId, this.studioUrl).subscribe({
      next: (res) => {
        this.urlCheck.set(res);
        this.feedback.set(res.isAllowed ? 'Studio URL passed allowlist & SSRF checks.' : (res.rejectionReason ?? 'Blocked'));
        this.isError.set(!res.isAllowed);
      },
      error: () => {
        this.feedback.set('Failed to validate Studio URL.');
        this.isError.set(true);
      },
    });
  }

  connect(): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;

    const pw = this.password;
    this.password = ''; // Clear password from component state immediately on submit.

    this.api.connectStudio(jobId, this.studioUrl, this.username, pw).subscribe({
      next: (s) => {
        this.session.set(s);
        this.feedback.set('Studio session initialized with volatile protected credentials.');
        this.isError.set(false);
      },
      error: (err) => {
        this.feedback.set(err?.error?.error ?? 'Studio connection failed.');
        this.isError.set(true);
      },
    });
  }

  confirmMfa(): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;
    this.api.confirmStudioMfa(jobId, this.mfaRemarks).subscribe({
      next: (s) => {
        this.session.set(s);
        this.feedback.set('MFA completion confirmed. Studio access is authenticated.');
        this.isError.set(false);
      },
      error: (err) => {
        this.feedback.set(err?.error?.error ?? 'Failed to confirm MFA.');
        this.isError.set(true);
      },
    });
  }

  disconnect(): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;
    this.api.disconnectStudio(jobId, 'Employee requested disconnect').subscribe({
      next: (s) => {
        this.session.set(s);
        this.feedback.set('Studio session closed and volatile credentials cleared.');
        this.isError.set(false);
      },
      error: (err) => {
        this.feedback.set(err?.error?.error ?? 'Failed to disconnect session.');
        this.isError.set(true);
      },
    });
  }

  sessionTone(state: string): 'neutral' | 'info' | 'success' | 'warning' | 'danger' {
    switch (state) {
      case 'Authenticated':
        return 'success';
      case 'AwaitingMfa':
        return 'warning';
      case 'Failed':
        return 'danger';
      case 'Initialized':
        return 'info';
      default:
        return 'neutral';
    }
  }
}
