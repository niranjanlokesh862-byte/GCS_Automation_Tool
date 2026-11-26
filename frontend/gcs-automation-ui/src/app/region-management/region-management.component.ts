import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { ApiClientService } from '../core/services/api-client.service';
import { PreCheckSummary, UpdateJobSummary } from '../core/models/workflow.models';
import { StatusBadgeComponent } from '../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-region-management',
  standalone: true,
  imports: [FormsModule, StatusBadgeComponent],
  template: `
    <div class="region-layout">
      <section class="panel">
        <div class="panel-header">
          <div>
            <p class="eyebrow">Module 4 • Customer Studio is the Authoritative Source</p>
            <h2>Studio Region Discovery &amp; Reconciliation</h2>
          </div>
          <select [ngModel]="selectedJobId()" (ngModelChange)="onJobSelected($event)" aria-label="Select Update Job">
            <option value="">-- Select Update Job --</option>
            @for (job of jobs(); track job.id) {
              <option [value]="job.id">{{ job.jobReferenceNumber }} — {{ job.customerName }}</option>
            }
          </select>
        </div>

        <div class="policy-note">
          <strong>Mandatory Business Rule:</strong>
          Region Instruction Excel is supporting reference only and never overrides Customer Studio.
          Global, Transportation, and PCN entries are classified separately from geographical regions.
          Japan is isolated from standard regional loops.
        </div>

        @if (message()) {
          <p class="msg" [class.error]="isError()">{{ message() }}</p>
        }

        @if (summary(); as s) {
          <div class="count-compare" [class.mismatch]="s.hasRegionMismatch">
            <div>
              <strong>Expected Geographical Regions (Ticket):</strong> {{ s.expectedRegionCount ?? 'Not Specified' }}
              &nbsp;|&nbsp;
              <strong>Detected Geographical Regions (Studio):</strong> {{ s.detectedGeographicalRegionCount }}
            </div>
            <app-status-badge
              [label]="s.hasRegionMismatch ? 'MISMATCH — APPROVAL REQUIRED' : 'MATCH / RECONCILED'"
              [tone]="s.hasRegionMismatch ? 'danger' : 'success'"
            />
          </div>

          <div class="table-wrap">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Studio Screen</th>
                  <th>Region / Entry Name</th>
                  <th>Category</th>
                  <th>Standard Resync?</th>
                  <th>Confirmation</th>
                </tr>
              </thead>
              <tbody>
                @for (r of s.discoveredRegions; track r.id) {
                  <tr>
                    <td>{{ r.sourceScreen }}</td>
                    <td><strong>{{ r.regionCodeOrName }}</strong></td>
                    <td>
                      <select [(ngModel)]="categoryEdits[r.id]">
                        <option value="Geographical">Geographical</option>
                        <option value="Global">Global</option>
                        <option value="Transportation">Transportation</option>
                        <option value="Pcn">PCN</option>
                        <option value="Japan">Japan (Isolated)</option>
                        <option value="Unclassified">Unclassified</option>
                      </select>
                    </td>
                    <td>
                      @if (r.isJapan) {
                        <app-status-badge label="EXCLUDED (JAPAN)" tone="warning" />
                      } @else if (categoryEdits[r.id] === 'Geographical') {
                        <app-status-badge label="Included" tone="success" />
                      } @else {
                        <app-status-badge label="Separate Category" tone="info" />
                      }
                    </td>
                    <td>
                      <app-status-badge
                        [label]="r.isConfirmedByEmployee ? 'Confirmed' : 'Pending Review'"
                        [tone]="r.isConfirmedByEmployee ? 'success' : 'warning'"
                      />
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>

          <div class="confirm-bar">
            <input type="text" [(ngModel)]="remarks" placeholder="Investigation notes / approval remarks" />
            <button type="button" class="btn-primary" (click)="confirmRegions()">
              Confirm Region List &amp; Categories
            </button>
          </div>
        } @else if (selectedJobId()) {
          <p class="muted">No Studio region discoveries recorded for this job yet.</p>
        }
      </section>
    </div>
  `,
  styles: `
    .region-layout { display: grid; gap: 1.25rem; }
    .panel { background: #ffffff; border: 1px solid #cbd5e1; border-radius: 12px; padding: 1.25rem 1.5rem; }
    .panel-header { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 1rem; margin-bottom: 1rem; }
    .eyebrow { margin: 0 0 0.2rem; font-size: 0.75rem; font-weight: 700; text-transform: uppercase; letter-spacing: 0.06em; color: #475569; }
    h2 { margin: 0; color: #0f172a; }
    select, input { padding: 0.45rem 0.65rem; border: 1px solid #cbd5e1; border-radius: 8px; font-size: 0.88rem; }
    .policy-note { background: #eff6ff; border-left: 4px solid #1d4ed8; padding: 0.75rem 1rem; border-radius: 6px; font-size: 0.86rem; margin-bottom: 1rem; }
    .count-compare { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 0.75rem; padding: 0.75rem 1rem; border-radius: 8px; background: #f0fdf4; border: 1px solid #bbf7d0; margin-bottom: 1rem; }
    .count-compare.mismatch { background: #fef2f2; border-color: #fecaca; }
    .table-wrap { overflow-x: auto; }
    .data-table { width: 100%; border-collapse: collapse; font-size: 0.86rem; }
    .data-table th, .data-table td { padding: 0.55rem 0.7rem; border-bottom: 1px solid #e2e8f0; text-align: left; }
    .confirm-bar { margin-top: 1.25rem; display: flex; flex-wrap: wrap; gap: 0.75rem; align-items: center; }
    .confirm-bar input { flex: 1; min-width: 240px; }
    .btn-primary { background: #1d4ed8; color: #ffffff; border: none; border-radius: 8px; padding: 0.55rem 1rem; font-weight: 600; cursor: pointer; }
    .msg { font-weight: 600; color: #166534; }
    .msg.error { color: #b91c1c; }
    .muted { color: #475569; }
  `,
})
export class RegionManagementComponent implements OnInit {
  private readonly api = inject(ApiClientService);
  private readonly route = inject(ActivatedRoute);

  readonly jobs = signal<UpdateJobSummary[]>([]);
  readonly selectedJobId = signal('');
  readonly summary = signal<PreCheckSummary | null>(null);
  readonly message = signal('');
  readonly isError = signal(false);

  categoryEdits: Record<string, string> = {};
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
    this.api.getPreCheckSummary(jobId).subscribe({
      next: (s) => this.applySummary(s),
      error: () => this.summary.set(null),
    });
  }

  confirmRegions(): void {
    const jobId = this.selectedJobId();
    const s = this.summary();
    if (!jobId || !s) return;

    const overrides = s.discoveredRegions.map((r) => ({
      regionDiscoveryId: r.id,
      category: this.categoryEdits[r.id] ?? r.category,
      confirm: true,
    }));

    this.api.confirmRegions(jobId, overrides, this.remarks).subscribe({
      next: (updated) => {
        this.applySummary(updated);
        this.message.set('Studio region list confirmed.');
        this.isError.set(false);
      },
      error: (err) => {
        this.message.set(err?.error?.error ?? 'Failed to confirm regions.');
        this.isError.set(true);
      },
    });
  }

  private applySummary(s: PreCheckSummary): void {
    this.summary.set(s);
    const edits: Record<string, string> = {};
    for (const r of s.discoveredRegions) {
      edits[r.id] = r.category;
    }
    this.categoryEdits = edits;
  }
}
