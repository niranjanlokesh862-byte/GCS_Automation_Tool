import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ApiClientService } from '../core/services/api-client.service';
import { PreCheckSummary, UpdateJobSummary } from '../core/models/workflow.models';
import { StatusBadgeComponent } from '../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-pre-check',
  standalone: true,
  imports: [FormsModule, RouterLink, StatusBadgeComponent],
  template: `
    <div class="precheck-layout">
      <section class="panel">
        <div class="panel-header">
          <div>
            <p class="eyebrow">Module 6 • Studio Version, ChemAdvisor, Subformat &amp; Rule Group Verification</p>
            <h2>Automated Pre-Check</h2>
          </div>
          <div class="controls-row">
            <select [ngModel]="selectedJobId()" (ngModelChange)="onJobSelected($event)" aria-label="Select Update Job">
              <option value="">-- Select Update Job --</option>
              @for (job of jobs(); track job.id) {
                <option [value]="job.id">{{ job.jobReferenceNumber }} — {{ job.customerName }}</option>
              }
            </select>
            @if (selectedJobId()) {
              <a class="btn-secondary" [routerLink]="['/region-management']" [queryParams]="{ jobId: selectedJobId() }">
                Review Studio Regions
              </a>
            }
          </div>
        </div>

        @if (message()) {
          <p class="msg" [class.error]="isError()">{{ message() }}</p>
        }

        @if (summary(); as s) {
          <div class="cards-grid">
            <article class="kpi-card">
              <span class="kpi-label">Studio Version (? → About → Version)</span>
              <strong>{{ s.studioVersion?.detectedVersion || 'Not Verified' }}</strong>
              <app-status-badge [label]="s.studioVersion?.status || 'NotVerified'" [tone]="tone(s.studioVersion?.status)" />
            </article>

            <article class="kpi-card">
              <span class="kpi-label">ChemAdvisor Quarter (RegLoader/Browser)</span>
              <strong>{{ s.chemAdvisor?.detectedQuarterRelease || 'Not Verified' }}</strong>
              <app-status-badge [label]="s.chemAdvisor?.status || 'NotVerified'" [tone]="tone(s.chemAdvisor?.status)" />
            </article>

            <article class="kpi-card">
              <span class="kpi-label">Geographical Regions (Studio vs Ticket)</span>
              <strong>{{ s.detectedGeographicalRegionCount }} / {{ s.expectedRegionCount ?? '?' }}</strong>
              <app-status-badge
                [label]="s.hasRegionMismatch ? 'MISMATCH' : 'RECONCILED'"
                [tone]="s.hasRegionMismatch ? 'danger' : 'success'"
              />
            </article>

            <article class="kpi-card">
              <span class="kpi-label">Japan / Transport / PCN</span>
              <div class="flag-badges">
                <app-status-badge [label]="'Japan: ' + s.japanStatus" [tone]="tone(s.japanStatus)" />
                <app-status-badge [label]="'Transport: ' + s.transportationStatus" [tone]="tone(s.transportationStatus)" />
                <app-status-badge [label]="'PCN: ' + s.pcnStatus" [tone]="tone(s.pcnStatus)" />
              </div>
            </article>
          </div>

          <div class="table-wrap">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Category</th>
                  <th>Check</th>
                  <th>Expected</th>
                  <th>Detected</th>
                  <th>Status</th>
                  <th>Remarks</th>
                </tr>
              </thead>
              <tbody>
                @for (c of s.checks; track c.id) {
                  <tr>
                    <td>{{ c.checkCategory }}</td>
                    <td><strong>{{ c.checkName }}</strong></td>
                    <td>{{ c.expectedValue || '-' }}</td>
                    <td>{{ c.detectedValue || '-' }}</td>
                    <td><app-status-badge [label]="c.status" [tone]="tone(c.status)" /></td>
                    <td>{{ c.remarks || '-' }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>

          <div class="approval-bar">
            <input type="text" [(ngModel)]="approvalRemarks" placeholder="Employee pre-check verification remarks" />
            <div class="btn-group">
              <button type="button" class="btn-primary" (click)="decide('Approved')">Approve Pre-Check</button>
              <button type="button" class="btn-secondary" (click)="decide('Paused')">Pause</button>
              <button type="button" class="btn-danger" (click)="decide('Declined')">Decline</button>
            </div>
          </div>
        } @else if (selectedJobId()) {
          <p class="muted">Pre-check has not been executed yet for this job.</p>
        }
      </section>
    </div>
  `,
  styles: `
    .precheck-layout { display: grid; gap: 1.25rem; }
    .panel { background: #ffffff; border: 1px solid #cbd5e1; border-radius: 12px; padding: 1.25rem 1.5rem; }
    .panel-header { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 1rem; margin-bottom: 1rem; }
    .eyebrow { margin: 0 0 0.2rem; font-size: 0.75rem; font-weight: 700; text-transform: uppercase; letter-spacing: 0.06em; color: #475569; }
    h2 { margin: 0; color: #0f172a; }
    .controls-row { display: flex; gap: 0.75rem; align-items: center; flex-wrap: wrap; }
    select, input { padding: 0.48rem 0.65rem; border: 1px solid #cbd5e1; border-radius: 8px; font-size: 0.88rem; }
    .cards-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap: 0.9rem; margin-bottom: 1.2rem; }
    .kpi-card { background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 10px; padding: 0.9rem; display: flex; flex-direction: column; gap: 0.45rem; align-items: flex-start; }
    .kpi-label { font-size: 0.78rem; color: #475569; font-weight: 600; }
    .flag-badges { display: flex; flex-direction: column; gap: 0.3rem; }
    .table-wrap { overflow-x: auto; }
    .data-table { width: 100%; border-collapse: collapse; font-size: 0.86rem; }
    .data-table th, .data-table td { padding: 0.55rem 0.7rem; border-bottom: 1px solid #e2e8f0; text-align: left; }
    .approval-bar { margin-top: 1.25rem; padding-top: 1rem; border-top: 1px solid #e2e8f0; display: flex; flex-wrap: wrap; gap: 0.75rem; justify-content: space-between; align-items: center; }
    .approval-bar input { flex: 1; min-width: 240px; }
    .btn-group { display: flex; gap: 0.5rem; }
    .btn-primary, .btn-secondary, .btn-danger { border-radius: 8px; font-weight: 600; font-size: 0.86rem; padding: 0.5rem 0.9rem; cursor: pointer; text-decoration: none; border: none; }
    .btn-primary { background: #1d4ed8; color: #ffffff; }
    .btn-secondary { background: #f1f5f9; border: 1px solid #cbd5e1; color: #0f172a; }
    .btn-danger { background: #dc2626; color: #ffffff; }
    .msg { font-weight: 600; color: #166534; }
    .msg.error { color: #b91c1c; }
    .muted { color: #475569; }
  `,
})
export class PreCheckComponent implements OnInit {
  private readonly api = inject(ApiClientService);
  private readonly route = inject(ActivatedRoute);

  readonly jobs = signal<UpdateJobSummary[]>([]);
  readonly selectedJobId = signal('');
  readonly summary = signal<PreCheckSummary | null>(null);
  readonly message = signal('');
  readonly isError = signal(false);

  approvalRemarks = '';

  ngOnInit(): void {
    const queryJobId = this.route.snapshot.queryParamMap.get('jobId');
    this.api.listJobs().subscribe({
      next: (jobs) => {
        this.jobs.set(jobs);
        const initialId = queryJobId || jobs[0]?.id || '';
        if (initialId) this.onJobSelected(initialId);
      },
    });
  }

  onJobSelected(jobId: string): void {
    this.selectedJobId.set(jobId);
    if (!jobId) {
      this.summary.set(null);
      return;
    }
    this.api.getPreCheckSummary(jobId).subscribe({
      next: (s) => this.summary.set(s),
      error: () => this.summary.set(null),
    });
  }

  decide(decision: 'Approved' | 'Declined' | 'Paused'): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;
    this.api.decidePreCheckApproval(jobId, decision, this.approvalRemarks).subscribe({
      next: (s) => {
        this.summary.set(s);
        this.message.set(`Pre-Check decision '${decision}' saved. Job status: ${s.jobStatus}`);
        this.isError.set(false);
      },
      error: (err) => {
        this.message.set(err?.error?.error ?? 'Failed to record Pre-Check decision.');
        this.isError.set(true);
      },
    });
  }

  tone(status?: string): 'neutral' | 'info' | 'success' | 'warning' | 'danger' {
    switch (status) {
      case 'Match':
        return 'success';
      case 'Mismatch':
      case 'Blocked':
        return 'danger';
      case 'PendingReview':
      case 'NotVerified':
        return 'warning';
      default:
        return 'neutral';
    }
  }
}
