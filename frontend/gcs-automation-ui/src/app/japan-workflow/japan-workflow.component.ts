import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { ApiClientService } from '../core/services/api-client.service';
import {
  JapanWorkflowStatus,
  PendingApproval,
  UpdateJobSummary,
} from '../core/models/workflow.models';
import { StatusBadgeComponent } from '../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-japan-workflow',
  standalone: true,
  imports: [FormsModule, StatusBadgeComponent],
  template: `
    <div class="japan-layout">
      <section class="panel">
        <div class="panel-header">
          <div>
            <p class="eyebrow">Module 9 • Isolated Controlled Procedure</p>
            <h2>Japan Separate Controlled Workflow</h2>
          </div>
          <select [ngModel]="selectedJobId()" (ngModelChange)="onJobSelected($event)" aria-label="Select Update Job">
            <option value="">-- Select Update Job --</option>
            @for (job of jobs(); track job.id) {
              <option [value]="job.id">{{ job.jobReferenceNumber }} — {{ job.customerName }}</option>
            }
          </select>
        </div>

        <div class="isolation-banner">
          <strong>Mandatory Isolation Rule:</strong>
          Japan is never processed in standard Subformat or Rule Group loops. Without explicit authorized
          instructions and approved Japan SOP, status remains
          <code>NOT_PROCESSED — EXPLICIT JAPAN INSTRUCTION REQUIRED</code>. Destructive SQL/cleanup never runs automatically.
        </div>

        @if (message()) {
          <p class="msg" [class.error]="isError()">{{ message() }}</p>
        }

        @if (status(); as st) {
          <div class="summary-bar">
            <app-status-badge [label]="st.japanStatusLabel" [tone]="st.japanDetectedInStudio ? 'warning' : 'neutral'" />
            <app-status-badge
              [label]="st.hasApprovedJapanSop ? 'Approved Japan SOP Configured' : 'Japan SOP Missing'"
              [tone]="st.hasApprovedJapanSop ? 'success' : 'danger'"
            />
          </div>

          @if (st.detectedJapanEntries.length > 0) {
            <p class="muted"><strong>Detected Studio Japan Entries:</strong> {{ st.detectedJapanEntries.join(', ') }}</p>
          }

          <div class="japan-grid">
            <div class="card">
              <h3>Submit Explicit Japan Instructions</h3>
              <textarea
                rows="4"
                [(ngModel)]="explicitInstructions"
                placeholder="Enter explicit employee instructions for Japan (never invent procedures)..."
              ></textarea>

              <label class="checkbox-row">
                <input type="checkbox" [(ngModel)]="includesDestructiveCleanup" />
                Includes destructive Japan_Steps cleanup / SQL operation
              </label>

              @if (includesDestructiveCleanup) {
                <div class="safety-gates">
                  <strong>4-Gate Destructive Operation Safeguard:</strong>
                  <label class="checkbox-row">
                    <input type="checkbox" [(ngModel)]="verifiedBackupConfirmed" />
                    Verified appropriate backup exists
                  </label>
                  <label class="checkbox-row">
                    <input type="checkbox" [(ngModel)]="studioPermissionConfirmed" />
                    Company policy &amp; Studio permissions explicitly permit execution
                  </label>
                </div>
              }

              <div class="btn-group">
                <button type="button" class="btn-primary" (click)="submitInstruction()">
                  Submit Japan Instruction for Approval
                </button>
                <button type="button" class="btn-secondary" (click)="leaveNotProcessed()">
                  Record NOT_PROCESSED &amp; Continue
                </button>
              </div>
            </div>

            <div class="card">
              <h3>Authorized Japan Approval Gate</h3>
              @if (japanApproval(); as ap) {
                <p><strong>Instruction:</strong> {{ ap.promptMessage }}</p>
                <input type="text" [(ngModel)]="decisionRemarks" placeholder="Authorizer remarks" />
                <div class="btn-group">
                  <button type="button" class="btn-primary" (click)="decide(ap.id, 'Approved')">
                    Authorize Japan Execution
                  </button>
                  <button type="button" class="btn-danger" (click)="decide(ap.id, 'Declined')">
                    Decline
                  </button>
                </div>
              } @else {
                <p class="muted">No pending Japan approval request.</p>
              }
            </div>
          </div>
        }
      </section>
    </div>
  `,
  styles: `
    .japan-layout { display: grid; gap: 1.25rem; }
    .panel { background: #ffffff; border: 1px solid #cbd5e1; border-radius: 12px; padding: 1.25rem 1.5rem; }
    .panel-header { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 1rem; margin-bottom: 1rem; }
    .eyebrow { margin: 0 0 0.2rem; font-size: 0.75rem; font-weight: 700; text-transform: uppercase; letter-spacing: 0.06em; color: #475569; }
    h2, h3 { margin: 0 0 0.5rem; color: #0f172a; }
    select, input[type='text'], textarea { padding: 0.48rem 0.65rem; border: 1px solid #cbd5e1; border-radius: 8px; font-size: 0.88rem; width: 100%; }
    select { min-width: 240px; width: auto; }
    .isolation-banner { background: #fffbeb; border-left: 4px solid #d97706; padding: 0.75rem 1rem; border-radius: 6px; font-size: 0.86rem; margin-bottom: 1rem; }
    .summary-bar { display: flex; gap: 0.6rem; flex-wrap: wrap; margin-bottom: 0.75rem; }
    .japan-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(300px, 1fr)); gap: 1rem; margin-top: 1rem; }
    .card { background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 10px; padding: 1rem; display: flex; flex-direction: column; gap: 0.75rem; }
    .checkbox-row { display: flex; align-items: center; gap: 0.5rem; font-size: 0.86rem; font-weight: 600; }
    .safety-gates { background: #fef2f2; border: 1px solid #fecaca; border-radius: 8px; padding: 0.75rem; display: flex; flex-direction: column; gap: 0.45rem; font-size: 0.85rem; }
    .btn-group { display: flex; gap: 0.5rem; flex-wrap: wrap; }
    .btn-primary, .btn-secondary, .btn-danger { border-radius: 8px; font-weight: 600; font-size: 0.84rem; padding: 0.48rem 0.85rem; cursor: pointer; border: none; }
    .btn-primary { background: #1d4ed8; color: #ffffff; }
    .btn-secondary { background: #ffffff; border: 1px solid #cbd5e1; color: #0f172a; }
    .btn-danger { background: #dc2626; color: #ffffff; }
    .msg { font-weight: 600; color: #166534; }
    .msg.error { color: #b91c1c; }
    .muted { color: #475569; font-size: 0.88rem; }
  `,
})
export class JapanWorkflowComponent implements OnInit {
  private readonly api = inject(ApiClientService);
  private readonly route = inject(ActivatedRoute);

  readonly jobs = signal<UpdateJobSummary[]>([]);
  readonly selectedJobId = signal('');
  readonly status = signal<JapanWorkflowStatus | null>(null);
  readonly japanApproval = signal<PendingApproval | null>(null);
  readonly message = signal('');
  readonly isError = signal(false);

  explicitInstructions = '';
  includesDestructiveCleanup = false;
  verifiedBackupConfirmed = false;
  studioPermissionConfirmed = false;
  decisionRemarks = '';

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
      this.status.set(null);
      this.japanApproval.set(null);
      return;
    }
    this.refresh(jobId);
  }

  submitInstruction(): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;
    this.api
      .submitJapanInstruction(
        jobId,
        this.explicitInstructions,
        this.includesDestructiveCleanup,
        this.verifiedBackupConfirmed,
        this.studioPermissionConfirmed,
      )
      .subscribe({
        next: (st) => {
          this.status.set(st);
          this.message.set('Explicit Japan instruction submitted for authorization.');
          this.isError.set(false);
          this.refresh(jobId);
        },
        error: (err) => {
          this.message.set(err?.error?.error ?? 'Japan instruction submission blocked.');
          this.isError.set(true);
        },
      });
  }

  leaveNotProcessed(): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;
    this.api
      .decideJapanWorkflow(
        jobId,
        this.japanApproval()?.id ?? '00000000-0000-0000-0000-000000000000',
        'Declined',
        true,
        false,
        false,
        'No explicit Japan instruction supplied',
      )
      .subscribe({
        next: (st) => {
          this.status.set(st);
          this.message.set(st.japanStatusLabel);
          this.isError.set(false);
          this.refresh(jobId);
        },
      });
  }

  decide(approvalId: string, decision: 'Approved' | 'Declined'): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;
    this.api
      .decideJapanWorkflow(
        jobId,
        approvalId,
        decision,
        false,
        this.verifiedBackupConfirmed,
        this.studioPermissionConfirmed,
        this.decisionRemarks,
      )
      .subscribe({
        next: (st) => {
          this.status.set(st);
          this.message.set(`Japan decision '${decision}' recorded: ${st.japanStatusLabel}`);
          this.isError.set(false);
          this.refresh(jobId);
        },
        error: (err) => {
          this.message.set(err?.error?.error ?? 'Authorization blocked by Japan safety gates.');
          this.isError.set(true);
        },
      });
  }

  private refresh(jobId: string): void {
    this.api.getJapanStatus(jobId).subscribe({
      next: (s) => this.status.set(s),
      error: () => this.status.set(null),
    });
    this.api.listPendingApprovals(jobId).subscribe({
      next: (list) => {
        const match = list.find((a) => a.approvalType === 'JapanSpecificInstruction') ?? null;
        this.japanApproval.set(match);
      },
      error: () => this.japanApproval.set(null),
    });
  }
}
