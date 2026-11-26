import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { ApiClientService } from '../core/services/api-client.service';
import {
  PendingApproval,
  SubformatResyncSummary,
  UpdateJobSummary,
} from '../core/models/workflow.models';
import { StatusBadgeComponent } from '../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-subformat-resync',
  standalone: true,
  imports: [FormsModule, StatusBadgeComponent],
  template: `
    <div class="subformat-layout">
      <section class="panel">
        <div class="panel-header">
          <div>
            <p class="eyebrow">Module 8 • Standard Order: Supplement → Reference → Labels → Reserved Data</p>
            <h2>Subformat from GCS Resync</h2>
          </div>
          <div class="controls-row">
            <select [ngModel]="selectedJobId()" (ngModelChange)="onJobSelected($event)" aria-label="Select Update Job">
              <option value="">-- Select Update Job --</option>
              @for (job of jobs(); track job.id) {
                <option [value]="job.id">{{ job.jobReferenceNumber }} — {{ job.customerName }}</option>
              }
            </select>
            @if (selectedJobId() && summary()?.records?.length === 0) {
              <button type="button" class="btn-primary" (click)="initializeQueue()">Initialize Region Queue</button>
            }
          </div>
        </div>

        @if (message()) {
          <p class="msg" [class.error]="isError()">{{ message() }}</p>
        }

        @if (summary(); as s) {
          <div class="summary-bar">
            <app-status-badge [label]="'Job Status: ' + s.jobStatus" tone="info" />
            <app-status-badge [label]="'Active Region: ' + (s.activeRegion || 'All Complete')" tone="success" />
            <app-status-badge [label]="'Standard Regions (Japan Excluded): ' + s.standardRegions.length" tone="neutral" />
            @if (s.deferredPcnRecords.length > 0) {
              <app-status-badge
                [label]="'PCN Deferred Until After Rule Group: ' + s.deferredPcnRecords.length"
                tone="warning"
              />
            }
          </div>

          @if (pendingApprovals().length > 0) {
            <div class="checkpoint-box">
              <h3>Employee Action Checkpoints</h3>
              @for (ap of pendingApprovals(); track ap.id) {
                <div class="checkpoint-item">
                  <div>
                    <strong>{{ ap.promptTitle }}</strong>
                    <p>{{ ap.promptMessage }}</p>
                  </div>
                  <div class="btn-group">
                    @if (ap.approvalType === 'ForceResync') {
                      <button type="button" class="btn-primary" (click)="decideForceResyncFromUi(ap, 'Approved')">
                        Approve Force Resync
                      </button>
                      <button type="button" class="btn-secondary" (click)="decideForceResyncFromUi(ap, 'Paused')">
                        Pause Workflow
                      </button>
                      <button type="button" class="btn-danger" (click)="decideForceResyncFromUi(ap, 'Declined')">
                        Decline
                      </button>
                    } @else {
                      <button type="button" class="btn-primary" (click)="continueCheckpoint(ap.id, 'Approved')">
                        Confirm &amp; Continue
                      </button>
                      <button type="button" class="btn-danger" (click)="continueCheckpoint(ap.id, 'Declined')">
                        Halt
                      </button>
                    }
                  </div>
                </div>
              }
            </div>
          }

          <div class="table-wrap">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Region</th>
                  <th>Order</th>
                  <th>Item</th>
                  <th>Present?</th>
                  <th>Initial Action</th>
                  <th>After Force Resync</th>
                  <th>Import Status</th>
                  <th>Final Action</th>
                  <th>Step Status</th>
                </tr>
              </thead>
              <tbody>
                @for (r of s.records; track r.id) {
                  <tr [class.active-region-row]="r.regionCode === s.activeRegion">
                    <td><strong>{{ r.regionCode }}</strong></td>
                    <td>{{ r.executionOrder }}</td>
                    <td>{{ r.itemDescription }}</td>
                    <td>{{ r.isPresentInStudio ? 'Yes' : 'Absent' }}</td>
                    <td>{{ r.initialAction || '-' }}</td>
                    <td>{{ r.actionAfterForceResync || '-' }}</td>
                    <td>{{ r.importStatus || '-' }}</td>
                    <td>{{ r.finalAction || '-' }}</td>
                    <td><app-status-badge [label]="r.stepStatus" [tone]="statusTone(r.stepStatus)" /></td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }
      </section>
    </div>
  `,
  styles: `
    .subformat-layout { display: grid; gap: 1.25rem; }
    .panel { background: #ffffff; border: 1px solid #cbd5e1; border-radius: 12px; padding: 1.25rem 1.5rem; }
    .panel-header { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 1rem; margin-bottom: 1rem; }
    .eyebrow { margin: 0 0 0.2rem; font-size: 0.75rem; font-weight: 700; text-transform: uppercase; letter-spacing: 0.06em; color: #475569; }
    h2, h3 { margin: 0 0 0.4rem; color: #0f172a; }
    .controls-row { display: flex; gap: 0.75rem; flex-wrap: wrap; }
    select { padding: 0.45rem 0.65rem; border: 1px solid #cbd5e1; border-radius: 8px; min-width: 240px; }
    .summary-bar { display: flex; gap: 0.6rem; flex-wrap: wrap; margin-bottom: 1rem; }
    .checkpoint-box { background: #fffbeb; border: 1px solid #f59e0b; border-radius: 10px; padding: 1rem; margin-bottom: 1rem; }
    .checkpoint-item { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 0.75rem; padding-top: 0.5rem; border-top: 1px solid #fde68a; }
    .checkpoint-item p { margin: 0.2rem 0 0; font-size: 0.86rem; }
    .btn-group { display: flex; gap: 0.5rem; flex-wrap: wrap; }
    .btn-primary, .btn-secondary, .btn-danger { border-radius: 8px; font-weight: 600; font-size: 0.84rem; padding: 0.48rem 0.85rem; cursor: pointer; border: none; }
    .btn-primary { background: #1d4ed8; color: #ffffff; }
    .btn-secondary { background: #ffffff; border: 1px solid #cbd5e1; color: #0f172a; }
    .btn-danger { background: #dc2626; color: #ffffff; }
    .table-wrap { overflow-x: auto; }
    .data-table { width: 100%; border-collapse: collapse; font-size: 0.85rem; }
    .data-table th, .data-table td { padding: 0.5rem 0.65rem; border-bottom: 1px solid #e2e8f0; text-align: left; }
    .active-region-row { background: #f8fafc; }
    .msg { font-weight: 600; color: #166534; }
    .msg.error { color: #b91c1c; }
  `,
})
export class SubformatResyncComponent implements OnInit {
  private readonly api = inject(ApiClientService);
  private readonly route = inject(ActivatedRoute);

  readonly jobs = signal<UpdateJobSummary[]>([]);
  readonly selectedJobId = signal('');
  readonly summary = signal<SubformatResyncSummary | null>(null);
  readonly pendingApprovals = signal<PendingApproval[]>([]);
  readonly message = signal('');
  readonly isError = signal(false);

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
      this.pendingApprovals.set([]);
      return;
    }
    this.refresh(jobId);
  }

  initializeQueue(): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;
    this.api.initializeSubformatQueue(jobId).subscribe({
      next: (s) => {
        this.summary.set(s);
        this.message.set('Initialized standard non-Japan Subformat resync queue.');
        this.isError.set(false);
      },
      error: (err) => {
        this.message.set(err?.error?.error ?? 'Failed to initialize Subformat queue.');
        this.isError.set(true);
      },
    });
  }

  decideForceResyncFromUi(ap: PendingApproval, decision: 'Approved' | 'Declined' | 'Paused'): void {
    const jobId = this.selectedJobId();
    const s = this.summary();
    if (!jobId || !s) return;

    const target = s.records.find((r) => ap.relatedStudioRecord?.includes(r.regionCode));
    if (!target) return;

    this.api.decideForceResync(jobId, target.id, decision).subscribe({
      next: () => {
        this.message.set(`Force Resync decision '${decision}' recorded.`);
        this.isError.set(false);
        this.refresh(jobId);
      },
      error: (err) => {
        this.message.set(err?.error?.error ?? 'Failed to record Force Resync decision.');
        this.isError.set(true);
      },
    });
  }

  continueCheckpoint(approvalId: string, decision: 'Approved' | 'Declined' | 'Paused'): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;
    this.api.continueSubformatCheckpoint(jobId, approvalId, decision).subscribe({
      next: () => {
        this.message.set(`Checkpoint '${decision}' recorded.`);
        this.isError.set(false);
        this.refresh(jobId);
      },
      error: (err) => {
        this.message.set(err?.error?.error ?? 'Failed to continue checkpoint.');
        this.isError.set(true);
      },
    });
  }

  private refresh(jobId: string): void {
    this.api.getSubformatSummary(jobId).subscribe({
      next: (s) => this.summary.set(s),
      error: () => this.summary.set(null),
    });
    this.api.listPendingApprovals(jobId).subscribe({
      next: (list) => this.pendingApprovals.set(list),
      error: () => this.pendingApprovals.set([]),
    });
  }

  statusTone(status: string): 'neutral' | 'info' | 'success' | 'warning' | 'danger' {
    switch (status) {
      case 'Completed':
        return 'success';
      case 'WaitingApproval':
      case 'Deferred':
        return 'warning';
      case 'Blocked':
      case 'Failed':
        return 'danger';
      case 'InProgress':
        return 'info';
      default:
        return 'neutral';
    }
  }
}
