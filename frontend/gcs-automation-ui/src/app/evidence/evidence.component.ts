import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiClientService } from '../core/services/api-client.service';
import { EvidenceIndexItem, UpdateJobSummary } from '../core/models/workflow.models';
import { StatusBadgeComponent } from '../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-evidence',
  standalone: true,
  imports: [FormsModule, StatusBadgeComponent],
  template: `
    <div class="evidence-layout">
      <section class="panel">
        <div class="panel-header">
          <div>
            <p class="eyebrow">Module 12 • Masked Studio Evidence</p>
            <h2>Evidence Index &amp; Screenshots</h2>
          </div>
          <select [ngModel]="selectedJobId()" (ngModelChange)="onJobSelected($event)" aria-label="Select Update Job">
            <option value="">-- Select Update Job --</option>
            @for (job of jobs(); track job.id) {
              <option [value]="job.id">{{ job.jobReferenceNumber }} — {{ job.customerName }}</option>
            }
          </select>
        </div>

        @if (items().length === 0) {
          <p class="muted">No evidence artifacts captured for this job yet.</p>
        } @else {
          <div class="table-wrap">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Type</th>
                  <th>Region</th>
                  <th>Record</th>
                  <th>File</th>
                  <th>Masked?</th>
                  <th>Captured (UTC)</th>
                  <th>Action</th>
                </tr>
              </thead>
              <tbody>
                @for (item of items(); track item.id) {
                  <tr>
                    <td>{{ item.evidenceType }}</td>
                    <td>{{ item.regionCode || '-' }}</td>
                    <td>{{ item.relatedRecordName || '-' }}</td>
                    <td>{{ item.fileName }}</td>
                    <td>
                      <app-status-badge
                        [label]="item.isSecretMasked ? 'Secret Masked' : 'Review'"
                        [tone]="item.isSecretMasked ? 'success' : 'warning'"
                      />
                    </td>
                    <td>{{ item.capturedAtUtc }}</td>
                    <td>
                      <a class="btn-link" [href]="fileUrl(item.id)" target="_blank" rel="noopener">Open Artifact</a>
                    </td>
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
    .evidence-layout { display: grid; gap: 1.25rem; }
    .panel { background: #ffffff; border: 1px solid #cbd5e1; border-radius: 12px; padding: 1.25rem 1.5rem; }
    .panel-header { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 1rem; margin-bottom: 1rem; }
    .eyebrow { margin: 0 0 0.2rem; font-size: 0.75rem; font-weight: 700; text-transform: uppercase; letter-spacing: 0.06em; color: #475569; }
    h2 { margin: 0; color: #0f172a; }
    select { padding: 0.45rem 0.65rem; border: 1px solid #cbd5e1; border-radius: 8px; min-width: 240px; }
    .table-wrap { overflow-x: auto; }
    .data-table { width: 100%; border-collapse: collapse; font-size: 0.85rem; }
    .data-table th, .data-table td { padding: 0.5rem 0.65rem; border-bottom: 1px solid #e2e8f0; text-align: left; }
    .btn-link { color: #1d4ed8; font-weight: 600; text-decoration: none; }
    .muted { color: #475569; }
  `,
})
export class EvidenceComponent implements OnInit {
  private readonly api = inject(ApiClientService);

  readonly jobs = signal<UpdateJobSummary[]>([]);
  readonly selectedJobId = signal('');
  readonly items = signal<EvidenceIndexItem[]>([]);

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
      this.items.set([]);
      return;
    }
    this.api.listEvidence(jobId).subscribe({
      next: (list) => this.items.set(list),
      error: () => this.items.set([]),
    });
  }

  fileUrl(evidenceId: string): string {
    return this.api.getEvidenceFileUrl(this.selectedJobId(), evidenceId);
  }
}
