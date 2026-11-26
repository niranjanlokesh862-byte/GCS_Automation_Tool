import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { ApiClientService } from '../core/services/api-client.service';
import {
  TicketAnalysisSummary,
  UpdateJobSummary,
} from '../core/models/workflow.models';
import { StatusBadgeComponent } from '../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-ticket-analysis',
  standalone: true,
  imports: [FormsModule, StatusBadgeComponent],
  template: `
    <div class="ticket-layout">
      <section class="panel">
        <div class="panel-header">
          <div>
            <p class="eyebrow">Module 2 • Extraction, Conflict Detection &amp; Classification Gate</p>
            <h2>Customer Ticket Analysis</h2>
          </div>
          <div class="controls-row">
            <select [ngModel]="selectedJobId()" (ngModelChange)="onJobSelected($event)" aria-label="Select Job">
              <option value="">-- Select Update Job --</option>
              @for (job of jobs(); track job.id) {
                <option [value]="job.id">{{ job.jobReferenceNumber }} — {{ job.customerName }}</option>
              }
            </select>
            <button type="button" class="btn-primary" [disabled]="!selectedJobId()" (click)="runAnalysis()">
              Analyze Uploaded Tickets
            </button>
          </div>
        </div>

        @if (message()) {
          <p class="msg" [class.error]="isError()">{{ message() }}</p>
        }

        @if (summary(); as s) {
          <div class="summary-bar">
            <app-status-badge [label]="'Job Status: ' + s.jobStatus" tone="info" />
            <app-status-badge [label]="'Extracted Fields: ' + s.totalFields" tone="neutral" />
            <app-status-badge [label]="'Conflicts: ' + s.conflictCount" [tone]="s.conflictCount > 0 ? 'danger' : 'success'" />
            <app-status-badge [label]="'Review Needed: ' + s.reviewRequiredCount" [tone]="s.reviewRequiredCount > 0 ? 'warning' : 'success'" />
          </div>

          <div class="table-wrap">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Field</th>
                  <th>Extracted Value</th>
                  <th>Confirmed Value *</th>
                  <th>Source Evidence</th>
                  <th>Flags</th>
                </tr>
              </thead>
              <tbody>
                @for (f of s.fields; track f.id) {
                  <tr>
                    <td><strong>{{ f.fieldName }}</strong></td>
                    <td>{{ f.extractedValue || '(Unreadable / Not Extracted)' }}</td>
                    <td>
                      <input
                        type="text"
                        class="confirm-input"
                        [(ngModel)]="confirmedEdits[f.id]"
                        placeholder="Confirm or correct value"
                      />
                    </td>
                    <td>
                      <div class="evidence-cell">
                        <small>{{ f.sourcePageOrLocation }}</small>
                        <div>{{ f.sourceEvidenceSnippet }}</div>
                      </div>
                    </td>
                    <td>
                      @if (f.hasConflict) {
                        <app-status-badge label="CONFLICT" tone="danger" />
                      } @else if (f.requiresReview && !f.isConfirmed) {
                        <app-status-badge label="REVIEW REQUIRED" tone="warning" />
                      } @else if (f.isConfirmed) {
                        <app-status-badge label="CONFIRMED" tone="success" />
                      } @else {
                        <app-status-badge label="PENDING" tone="neutral" />
                      }
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>

          <div class="gate-box">
            <label>
              Customer Classification Gate:
              <select [(ngModel)]="selectedClassification">
                <option value="ELite">eLite (Continue after verification)</option>
                <option value="ManagedServices">Managed Services (Pause &amp; Route to PM Team)</option>
                <option value="Unknown">Unknown (Pause for Confirmation)</option>
                <option value="Other">Other</option>
              </select>
            </label>
            <button type="button" class="btn-primary" (click)="confirmAll()">
              Confirm Values &amp; Evaluate Classification Gate
            </button>
          </div>
        }
      </section>
    </div>
  `,
  styles: `
    .ticket-layout { display: grid; gap: 1.25rem; }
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
    h2 { margin: 0; color: #0f172a; }
    .controls-row { display: flex; gap: 0.75rem; flex-wrap: wrap; }
    select, .confirm-input {
      padding: 0.45rem 0.65rem;
      border: 1px solid #cbd5e1;
      border-radius: 8px;
      font-size: 0.88rem;
    }
    .confirm-input { width: 100%; min-width: 180px; }
    .btn-primary {
      background: #1d4ed8;
      color: #ffffff;
      border: none;
      padding: 0.55rem 1rem;
      border-radius: 8px;
      font-weight: 600;
      cursor: pointer;
    }
    .btn-primary:disabled { opacity: 0.55; cursor: not-allowed; }
    .summary-bar { display: flex; gap: 0.6rem; flex-wrap: wrap; margin-bottom: 1rem; }
    .table-wrap { overflow-x: auto; }
    .data-table { width: 100%; border-collapse: collapse; font-size: 0.86rem; }
    .data-table th, .data-table td {
      padding: 0.6rem 0.7rem;
      border-bottom: 1px solid #e2e8f0;
      text-align: left;
      vertical-align: top;
    }
    .evidence-cell { max-width: 320px; color: #334155; }
    .evidence-cell small { color: #64748b; display: block; }
    .gate-box {
      margin-top: 1.25rem;
      padding-top: 1rem;
      border-top: 1px solid #e2e8f0;
      display: flex;
      flex-wrap: wrap;
      justify-content: space-between;
      align-items: center;
      gap: 1rem;
    }
    .gate-box label { display: flex; align-items: center; gap: 0.6rem; font-weight: 600; font-size: 0.9rem; }
    .msg { font-weight: 600; color: #166534; }
    .msg.error { color: #b91c1c; }
  `,
})
export class TicketAnalysisComponent implements OnInit {
  private readonly api = inject(ApiClientService);
  private readonly route = inject(ActivatedRoute);

  readonly jobs = signal<UpdateJobSummary[]>([]);
  readonly selectedJobId = signal('');
  readonly summary = signal<TicketAnalysisSummary | null>(null);
  readonly message = signal('');
  readonly isError = signal(false);

  confirmedEdits: Record<string, string> = {};
  selectedClassification = 'Unknown';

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

  onJobSelected(jobId: string): void {
    this.selectedJobId.set(jobId);
    const job = this.jobs().find((j) => j.id === jobId);
    if (job) {
      this.selectedClassification = job.customerClassification;
    }
    if (!jobId) {
      this.summary.set(null);
      return;
    }
    this.api.getTicketFields(jobId).subscribe({
      next: (s) => this.applySummary(s),
      error: () => this.summary.set(null),
    });
  }

  runAnalysis(): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;
    this.api.analyzeTickets(jobId).subscribe({
      next: (s) => {
        this.applySummary(s);
        this.message.set(`Extracted ${s.totalFields} field(s). Please verify values below.`);
        this.isError.set(false);
      },
      error: (err) => {
        this.message.set(err?.error?.error ?? 'Ticket analysis failed.');
        this.isError.set(true);
      },
    });
  }

  confirmAll(): void {
    const jobId = this.selectedJobId();
    const s = this.summary();
    if (!jobId || !s) return;

    const confirmations = s.fields
      .map((f) => ({
        fieldId: f.id,
        confirmedValue: (this.confirmedEdits[f.id] ?? '').trim(),
      }))
      .filter((c) => c.confirmedValue.length > 0);

    this.api.confirmTicketFields(jobId, this.selectedClassification, confirmations).subscribe({
      next: (updated) => {
        this.applySummary(updated);
        this.message.set(`Confirmed! Current job status: ${updated.jobStatus}`);
        this.isError.set(false);
      },
      error: (err) => {
        this.message.set(err?.error?.error ?? 'Could not confirm ticket fields.');
        this.isError.set(true);
      },
    });
  }

  private applySummary(s: TicketAnalysisSummary): void {
    this.summary.set(s);
    const edits: Record<string, string> = {};
    for (const f of s.fields) {
      edits[f.id] = f.confirmedValue ?? f.extractedValue ?? '';
    }
    this.confirmedEdits = edits;
  }
}
