import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { ApiClientService } from '../core/services/api-client.service';
import { BackupSummary, UpdateJobSummary } from '../core/models/workflow.models';
import { StatusBadgeComponent } from '../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-template-backup',
  standalone: true,
  imports: [FormsModule, StatusBadgeComponent],
  template: `
    <div class="backup-layout">
      <section class="panel">
        <div class="panel-header">
          <div>
            <p class="eyebrow">Module 7 • Authoring → Power Designer</p>
            <h2>Old Authoring Template Backup</h2>
          </div>
          <select [ngModel]="selectedJobId()" (ngModelChange)="onJobSelected($event)" aria-label="Select Update Job">
            <option value="">-- Select Update Job --</option>
            @for (job of jobs(); track job.id) {
              <option [value]="job.id">{{ job.jobReferenceNumber }} — {{ job.customerName }}</option>
            }
          </select>
        </div>

        @if (message()) {
          <p class="msg" [class.error]="isError()">{{ message() }}</p>
        }

        @if (summary(); as s) {
          <div class="policy-card">
            @if (s.configuredPolicy; as pol) {
              <strong>Central SOP Policy:</strong>
              Code: <code>{{ pol.backupCode }}</code> •
              Description Pattern: <code>{{ pol.descriptionPrefix }}{{ pol.dateFormat }}</code> •
              Source Template: <code>{{ pol.sourceTemplateName }}</code>
            } @else {
              <span class="warn-text">BackupSopConfig/DefaultPolicy is not configured in Administration yet.</span>
            }
          </div>

          <div class="summary-bar">
            <app-status-badge [label]="'Applicable Non-Japan Regions: ' + s.applicableRegions.length" tone="info" />
            <app-status-badge
              [label]="s.allApplicableRegionsVerified ? 'ALL VERIFIED IN STUDIO' : 'VERIFICATION PENDING'"
              [tone]="s.allApplicableRegionsVerified ? 'success' : 'warning'"
            />
          </div>

          <div class="table-wrap">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Region</th>
                  <th>Backup Code</th>
                  <th>Description</th>
                  <th>Source Template</th>
                  <th>Studio Verified</th>
                  <th>Completion Result</th>
                </tr>
              </thead>
              <tbody>
                @for (b of s.backups; track b.id) {
                  <tr>
                    <td><strong>{{ b.regionCode }}</strong></td>
                    <td>{{ b.backupCode }}</td>
                    <td>{{ b.backupDescription }}</td>
                    <td>{{ b.sourceTemplateName }}</td>
                    <td>
                      <app-status-badge
                        [label]="b.isVerifiedInStudio ? 'VERIFIED' : 'NOT VERIFIED'"
                        [tone]="b.isVerifiedInStudio ? 'success' : 'danger'"
                      />
                    </td>
                    <td>{{ b.completionResult }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>

          <div class="confirm-bar">
            <input type="text" [(ngModel)]="remarks" placeholder="Backup confirmation remarks" />
            <div class="btn-group">
              <button type="button" class="btn-primary" [disabled]="!s.allApplicableRegionsVerified" (click)="confirm('Approved')">
                Confirm All Backups &amp; Proceed
              </button>
              <button type="button" class="btn-secondary" (click)="confirm('Paused')">Pause</button>
              <button type="button" class="btn-danger" (click)="confirm('Declined')">Decline</button>
            </div>
          </div>
        } @else if (selectedJobId()) {
          <p class="muted">No backup summary loaded yet.</p>
        }
      </section>
    </div>
  `,
  styles: `
    .backup-layout { display: grid; gap: 1.25rem; }
    .panel { background: #ffffff; border: 1px solid #cbd5e1; border-radius: 12px; padding: 1.25rem 1.5rem; }
    .panel-header { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 1rem; margin-bottom: 1rem; }
    .eyebrow { margin: 0 0 0.2rem; font-size: 0.75rem; font-weight: 700; text-transform: uppercase; letter-spacing: 0.06em; color: #475569; }
    h2 { margin: 0; color: #0f172a; }
    select, input { padding: 0.45rem 0.65rem; border: 1px solid #cbd5e1; border-radius: 8px; font-size: 0.88rem; }
    .policy-card { background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 8px; padding: 0.75rem 1rem; margin-bottom: 1rem; font-size: 0.88rem; }
    .warn-text { color: #b45309; font-weight: 600; }
    .summary-bar { display: flex; gap: 0.6rem; flex-wrap: wrap; margin-bottom: 1rem; }
    .table-wrap { overflow-x: auto; }
    .data-table { width: 100%; border-collapse: collapse; font-size: 0.86rem; }
    .data-table th, .data-table td { padding: 0.55rem 0.7rem; border-bottom: 1px solid #e2e8f0; text-align: left; }
    .confirm-bar { margin-top: 1.25rem; padding-top: 1rem; border-top: 1px solid #e2e8f0; display: flex; flex-wrap: wrap; gap: 0.75rem; align-items: center; }
    .confirm-bar input { flex: 1; min-width: 240px; }
    .btn-group { display: flex; gap: 0.5rem; }
    .btn-primary, .btn-secondary, .btn-danger { border-radius: 8px; font-weight: 600; font-size: 0.86rem; padding: 0.5rem 0.9rem; cursor: pointer; border: none; }
    .btn-primary { background: #1d4ed8; color: #ffffff; }
    .btn-primary:disabled { opacity: 0.5; cursor: not-allowed; }
    .btn-secondary { background: #f1f5f9; border: 1px solid #cbd5e1; color: #0f172a; }
    .btn-danger { background: #dc2626; color: #ffffff; }
    .msg { font-weight: 600; color: #166534; }
    .msg.error { color: #b91c1c; }
    .muted { color: #475569; }
  `,
})
export class TemplateBackupComponent implements OnInit {
  private readonly api = inject(ApiClientService);
  private readonly route = inject(ActivatedRoute);

  readonly jobs = signal<UpdateJobSummary[]>([]);
  readonly selectedJobId = signal('');
  readonly summary = signal<BackupSummary | null>(null);
  readonly message = signal('');
  readonly isError = signal(false);

  remarks = '';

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
    this.api.getBackupSummary(jobId).subscribe({
      next: (s) => this.summary.set(s),
      error: () => this.summary.set(null),
    });
  }

  confirm(decision: 'Approved' | 'Declined' | 'Paused'): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;
    this.api.confirmBackupCompletion(jobId, decision, this.remarks).subscribe({
      next: (s) => {
        this.summary.set(s);
        this.message.set(`Backup decision '${decision}' saved. Job status: ${s.jobStatus}`);
        this.isError.set(false);
      },
      error: (err) => {
        this.message.set(err?.error?.error ?? 'Failed to confirm backups.');
        this.isError.set(true);
      },
    });
  }
}
