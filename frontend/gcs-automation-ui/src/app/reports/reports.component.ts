import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiClientService } from '../core/services/api-client.service';
import { JobReportPackage, UpdateJobSummary } from '../core/models/workflow.models';
import { StatusBadgeComponent } from '../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-reports',
  standalone: true,
  imports: [FormsModule, StatusBadgeComponent],
  template: `
    <div class="reports-layout">
      <section class="panel">
        <div class="panel-header">
          <div>
            <p class="eyebrow">Module 12 • Completion Package, Tracker Export &amp; Append-Only Audit</p>
            <h2>Reports &amp; Audit Export</h2>
          </div>
          <div class="controls-row">
            <select [ngModel]="selectedJobId()" (ngModelChange)="onJobSelected($event)" aria-label="Select Update Job">
              <option value="">-- Select Update Job --</option>
              @for (job of jobs(); track job.id) {
                <option [value]="job.id">{{ job.jobReferenceNumber }} — {{ job.customerName }}</option>
              }
            </select>
            @if (selectedJobId()) {
              <button type="button" class="btn-secondary" (click)="finalizeTracker()">Generate Completed Tracker</button>
              <a class="btn-secondary" [href]="auditCsvUrl()" target="_blank" rel="noopener">Export Audit CSV</a>
            }
          </div>
        </div>

        @if (message()) {
          <p class="msg" [class.error]="isError()">{{ message() }}</p>
        }

        @if (pkg(); as p) {
          <div class="summary-grid">
            <article class="kpi-card">
              <span class="kpi-label">Job Summary</span>
              <strong>{{ p.jobSummary.jobReferenceNumber }}</strong>
              <app-status-badge [label]="p.jobSummary.jobStatus" tone="info" />
              <small>{{ p.jobSummary.customerName }} • {{ p.jobSummary.requestedQuarter }}</small>
            </article>
            <article class="kpi-card">
              <span class="kpi-label">Completed Tracker Copy</span>
              <strong>{{ p.jobSummary.hasCompletedTrackerCopy ? p.jobSummary.completedTrackerFileName : 'Not Finalized' }}</strong>
              <app-status-badge
                [label]="p.jobSummary.hasCompletedTrackerCopy ? 'Preserved Original Untouched' : 'Working Copy Active'"
                [tone]="p.jobSummary.hasCompletedTrackerCopy ? 'success' : 'warning'"
              />
            </article>
            <article class="kpi-card">
              <span class="kpi-label">Pending / Blocked Items</span>
              <strong>{{ p.pendingAndBlockedItems.length }}</strong>
              <app-status-badge
                [label]="p.pendingAndBlockedItems.length === 0 ? 'Clear' : 'Review Items Present'"
                [tone]="p.pendingAndBlockedItems.length === 0 ? 'success' : 'warning'"
              />
            </article>
          </div>

          <h3>Region-Wise Completion Report</h3>
          <div class="table-wrap">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Region / Category</th>
                  <th>Category</th>
                  <th>Backup Verified</th>
                  <th>Subformat Progress</th>
                  <th>Rule Group Progress</th>
                  <th>Notes</th>
                </tr>
              </thead>
              <tbody>
                @for (r of p.regionReport; track r.regionOrCategory) {
                  <tr>
                    <td><strong>{{ r.regionOrCategory }}</strong></td>
                    <td>{{ r.category }}</td>
                    <td>{{ r.backupVerified ? 'Yes' : 'No' }}</td>
                    <td>{{ r.subformatProgress }}</td>
                    <td>{{ r.ruleGroupProgress }}</td>
                    <td>{{ r.notes || '-' }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>

          @if (p.pendingAndBlockedItems.length > 0) {
            <h3>Pending / Blocked Items Report</h3>
            <div class="table-wrap">
              <table class="data-table">
                <thead>
                  <tr>
                    <th>Area</th>
                    <th>Item</th>
                    <th>Status</th>
                    <th>Reason</th>
                  </tr>
                </thead>
                <tbody>
                  @for (pb of p.pendingAndBlockedItems; track pb.sourceArea + pb.itemName) {
                    <tr>
                      <td>{{ pb.sourceArea }}</td>
                      <td>{{ pb.itemName }}</td>
                      <td><app-status-badge [label]="pb.status" tone="warning" /></td>
                      <td>{{ pb.reason }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          }

          <h3>Append-Only Audit History ({{ p.auditHistory.length }})</h3>
          <div class="table-wrap">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Timestamp (UTC)</th>
                  <th>Event</th>
                  <th>Actor</th>
                  <th>Summary</th>
                </tr>
              </thead>
              <tbody>
                @for (a of p.auditHistory; track a.id) {
                  <tr>
                    <td>{{ a.occurredAtUtc }}</td>
                    <td><strong>{{ a.eventType }}</strong></td>
                    <td>{{ a.actorIdentity }}</td>
                    <td>{{ a.summary }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>

          <div class="final-box">
            <input type="text" [(ngModel)]="finalRemarks" placeholder="Final job completion approval remarks" />
            <div class="btn-group">
              <button type="button" class="btn-primary" (click)="finalApprove('Approved')">Approve Final Job Completion</button>
              <button type="button" class="btn-danger" (click)="finalApprove('Declined')">Decline</button>
            </div>
          </div>
        }
      </section>
    </div>
  `,
  styles: `
    .reports-layout { display: grid; gap: 1.25rem; }
    .panel { background: #ffffff; border: 1px solid #cbd5e1; border-radius: 12px; padding: 1.25rem 1.5rem; }
    .panel-header { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 1rem; margin-bottom: 1rem; }
    .eyebrow { margin: 0 0 0.2rem; font-size: 0.75rem; font-weight: 700; text-transform: uppercase; letter-spacing: 0.06em; color: #475569; }
    h2, h3 { margin: 1rem 0 0.5rem; color: #0f172a; }
    .panel-header h2 { margin: 0; }
    .controls-row { display: flex; gap: 0.6rem; flex-wrap: wrap; align-items: center; }
    select, input { padding: 0.45rem 0.65rem; border: 1px solid #cbd5e1; border-radius: 8px; font-size: 0.88rem; }
    .summary-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap: 0.9rem; margin-bottom: 1rem; }
    .kpi-card { background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 10px; padding: 0.9rem; display: flex; flex-direction: column; gap: 0.4rem; align-items: flex-start; }
    .kpi-label { font-size: 0.78rem; color: #475569; font-weight: 600; }
    .table-wrap { overflow-x: auto; margin-bottom: 1rem; }
    .data-table { width: 100%; border-collapse: collapse; font-size: 0.84rem; }
    .data-table th, .data-table td { padding: 0.5rem 0.65rem; border-bottom: 1px solid #e2e8f0; text-align: left; }
    .final-box { margin-top: 1.25rem; padding-top: 1rem; border-top: 1px solid #e2e8f0; display: flex; flex-wrap: wrap; gap: 0.75rem; align-items: center; }
    .final-box input { flex: 1; min-width: 240px; }
    .btn-group { display: flex; gap: 0.5rem; }
    .btn-primary, .btn-secondary, .btn-danger { border-radius: 8px; font-weight: 600; font-size: 0.84rem; padding: 0.48rem 0.85rem; cursor: pointer; text-decoration: none; border: none; }
    .btn-primary { background: #1d4ed8; color: #ffffff; }
    .btn-secondary { background: #f1f5f9; border: 1px solid #cbd5e1; color: #0f172a; }
    .btn-danger { background: #dc2626; color: #ffffff; }
    .msg { font-weight: 600; color: #166534; }
    .msg.error { color: #b91c1c; }
  `,
})
export class ReportsComponent implements OnInit {
  private readonly api = inject(ApiClientService);

  readonly jobs = signal<UpdateJobSummary[]>([]);
  readonly selectedJobId = signal('');
  readonly pkg = signal<JobReportPackage | null>(null);
  readonly message = signal('');
  readonly isError = signal(false);

  finalRemarks = '';

  ngOnInit(): void {
    this.api.listJobs().subscribe({
      next: (jobs) => {
        this.jobs.set(jobs);
        if (jobs[0]?.id) this.onJobSelected(jobs[0].id);
      },
    });
  }

  onJobSelected(jobId: string): void {
    this.selectedJobId.set(jobId);
    if (!jobId) {
      this.pkg.set(null);
      return;
    }
    this.api.getReportPackage(jobId).subscribe({
      next: (p) => this.pkg.set(p),
      error: () => this.pkg.set(null),
    });
  }

  finalizeTracker(): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;
    this.api.finalizeTracker(jobId).subscribe({
      next: () => {
        this.message.set('Completed tracker copy generated (original preserved immutably).');
        this.isError.set(false);
        this.onJobSelected(jobId);
      },
      error: (err) => {
        this.message.set(err?.error?.error ?? 'Failed to finalize tracker.');
        this.isError.set(true);
      },
    });
  }

  finalApprove(decision: 'Approved' | 'Declined'): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;
    this.api.finalApproveJob(jobId, decision, this.finalRemarks).subscribe({
      next: (p) => {
        this.pkg.set(p);
        this.message.set(`Final decision '${decision}' saved. Status: ${p.jobSummary.jobStatus}`);
        this.isError.set(false);
      },
      error: (err) => {
        this.message.set(err?.error?.error ?? 'Failed to record final approval.');
        this.isError.set(true);
      },
    });
  }

  auditCsvUrl(): string {
    return this.api.getAuditCsvUrl(this.selectedJobId());
  }
}
