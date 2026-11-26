import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiClientService } from '../core/services/api-client.service';
import {
  JobDocumentsOverview,
  UpdateJobSummary,
} from '../core/models/workflow.models';
import { StatusBadgeComponent } from '../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-update-jobs',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, StatusBadgeComponent],
  template: `
    <div class="jobs-layout">
      <section class="panel">
        <div class="panel-header">
          <div>
            <p class="eyebrow">Module 1 • Update Job Creation</p>
            <h2>Create Customer Update Job</h2>
          </div>
        </div>

        <form [formGroup]="jobForm" (ngSubmit)="createJob()" class="job-form">
          <label>
            Customer Code *
            <input type="text" formControlName="customerCode" placeholder="Enter customer code" />
          </label>
          <label>
            Customer Name *
            <input type="text" formControlName="customerName" placeholder="Enter customer name" />
          </label>
          <label>
            Environment Name *
            <input type="text" formControlName="environmentName" placeholder="e.g. UAT / PROD" />
          </label>
          <label>
            Environment Type *
            <select formControlName="environmentType">
              <option value="NonProduction">Non-Production</option>
              <option value="Production">Production</option>
            </select>
          </label>
          <label>
            Customer Classification *
            <select formControlName="customerClassification">
              <option value="Unknown">Unknown (Requires Confirmation)</option>
              <option value="ELite">eLite</option>
              <option value="ManagedServices">Managed Services</option>
              <option value="Other">Other</option>
            </select>
          </label>
          <label>
            Ticket Number *
            <input type="text" formControlName="ticketNumber" placeholder="Ticket reference" />
          </label>
          <label>
            Requested Quarter *
            <input type="text" formControlName="requestedQuarter" placeholder="Quarter from ticket" />
          </label>
          <label>
            Expected Region Count
            <input type="number" min="0" formControlName="expectedRegionCount" placeholder="Optional" />
          </label>
          <label class="full-span">
            Customer Studio URL *
            <input type="url" formControlName="studioUrl" placeholder="https://..." />
          </label>

          <div class="form-actions full-span">
            <button type="submit" class="btn-primary" [disabled]="jobForm.invalid || busy()">
              {{ busy() ? 'Creating...' : 'Create Update Job' }}
            </button>
          </div>
        </form>

        @if (feedbackMessage()) {
          <p class="feedback" [class.error]="isError()">{{ feedbackMessage() }}</p>
        }
      </section>

      <section class="panel">
        <div class="panel-header">
          <div>
            <p class="eyebrow">Active &amp; Recent Jobs</p>
            <h2>Select Job to Upload Excel Tracker &amp; Tickets</h2>
          </div>
          <button type="button" class="btn-secondary" (click)="loadJobs()">Refresh</button>
        </div>

        @if (jobs().length === 0) {
          <p class="muted">No update jobs found yet. Create a job above to upload your Excel tracker and ticket files.</p>
        } @else {
          <div class="table-wrap">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Job Ref</th>
                  <th>Customer</th>
                  <th>Ticket</th>
                  <th>Env</th>
                  <th>Status</th>
                  <th>Action</th>
                </tr>
              </thead>
              <tbody>
                @for (job of jobs(); track job.id) {
                  <tr [class.selected-row]="selectedJob()?.id === job.id">
                    <td><strong>{{ job.jobReferenceNumber }}</strong></td>
                    <td>{{ job.customerName }} ({{ job.customerCode }})</td>
                    <td>{{ job.ticketNumber }}</td>
                    <td>{{ job.environmentType }}</td>
                    <td><app-status-badge [label]="job.status" tone="info" /></td>
                    <td>
                      <button type="button" class="btn-link" (click)="selectJob(job)">Manage Files</button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }
      </section>

      @if (selectedJob(); as job) {
        <section class="panel">
          <div class="panel-header">
            <div>
              <p class="eyebrow">Module 1 &amp; 3 • Document Ingestion</p>
              <h2>Upload Files for {{ job.jobReferenceNumber }}</h2>
            </div>
            <div class="quick-links">
              <a class="btn-secondary" [routerLink]="['/tracker-management']" [queryParams]="{ jobId: job.id }">
                Open Excel Preview
              </a>
              <a class="btn-secondary" [routerLink]="['/ticket-analysis']" [queryParams]="{ jobId: job.id }">
                Analyze Tickets
              </a>
            </div>
          </div>

          <div class="upload-grid">
            <div class="upload-card">
              <h3>1. Customer Tracker Template (.xlsx)</h3>
              <p class="muted">Original workbook is preserved immutably; all visible and hidden sheets are discovered dynamically.</p>
              <input type="file" accept=".xlsx" (change)="onTrackerSelected($event)" />
              @if (documents()?.tracker; as tracker) {
                <div class="doc-meta">
                  <strong>Uploaded:</strong> {{ tracker.fileName }} ({{ documents()?.trackerSchema?.worksheetCount ?? 0 }} sheets)
                </div>
              }
            </div>

            <div class="upload-card">
              <h3>2. Customer Ticket Attachments (Multiple)</h3>
              <p class="muted">Supports PDF, DOCX, XLSX, images (PNG/JPG/TIFF/BMP), and TXT.</p>
              <input type="file" multiple accept=".pdf,.docx,.xlsx,.png,.jpg,.jpeg,.tif,.tiff,.bmp,.txt" (change)="onTicketsSelected($event)" />
              @if (documents()?.tickets?.length) {
                <ul class="doc-list">
                  @for (t of documents()!.tickets; track t.id) {
                    <li>{{ t.fileName }} — <small>{{ t.scanStatus }}</small></li>
                  }
                </ul>
              }
            </div>

            <div class="upload-card">
              <h3>3. Region Instruction Excel (.xlsx)</h3>
              <p class="muted">Supporting reference only. Customer Studio remains the authoritative source for regions.</p>
              <input type="file" accept=".xlsx" (change)="onRegionInstructionSelected($event)" />
              @if (documents()?.regionInstruction; as regDoc) {
                <div class="doc-meta">
                  <strong>Uploaded:</strong> {{ regDoc.fileName }}
                </div>
              }
            </div>
          </div>
        </section>
      }
    </div>
  `,
  styles: `
    .jobs-layout { display: grid; gap: 1.5rem; }
    .panel {
      background: #ffffff;
      border: 1px solid #cbd5e1;
      border-radius: 12px;
      padding: 1.25rem 1.5rem;
    }
    .panel-header {
      display: flex;
      justify-content: space-between;
      align-items: flex-start;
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
    h2 { margin: 0; font-size: 1.2rem; color: #0f172a; }
    .job-form {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(220px, 1fr));
      gap: 0.9rem;
    }
    .job-form label {
      display: flex;
      flex-direction: column;
      gap: 0.3rem;
      font-size: 0.85rem;
      font-weight: 600;
      color: #334155;
    }
    .job-form input,
    .job-form select {
      padding: 0.5rem 0.65rem;
      border: 1px solid #cbd5e1;
      border-radius: 8px;
      font-size: 0.9rem;
    }
    .full-span { grid-column: 1 / -1; }
    .btn-primary, .btn-secondary, .btn-link {
      border-radius: 8px;
      font-weight: 600;
      font-size: 0.88rem;
      cursor: pointer;
      text-decoration: none;
      display: inline-flex;
      align-items: center;
      gap: 0.4rem;
    }
    .btn-primary {
      background: #1d4ed8;
      color: #ffffff;
      border: none;
      padding: 0.6rem 1.1rem;
    }
    .btn-primary:disabled { opacity: 0.55; cursor: not-allowed; }
    .btn-secondary {
      background: #f1f5f9;
      color: #0f172a;
      border: 1px solid #cbd5e1;
      padding: 0.45rem 0.85rem;
    }
    .btn-link {
      background: transparent;
      border: none;
      color: #1d4ed8;
      padding: 0.2rem 0.4rem;
    }
    .feedback { margin: 0.85rem 0 0; font-size: 0.9rem; color: #166534; font-weight: 600; }
    .feedback.error { color: #b91c1c; }
    .table-wrap { overflow-x: auto; }
    .data-table { width: 100%; border-collapse: collapse; font-size: 0.88rem; }
    .data-table th, .data-table td {
      text-align: left;
      padding: 0.6rem 0.75rem;
      border-bottom: 1px solid #e2e8f0;
    }
    .selected-row { background: #eff6ff; }
    .upload-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(260px, 1fr));
      gap: 1rem;
    }
    .upload-card {
      background: #f8fafc;
      border: 1px dashed #94a3b8;
      border-radius: 10px;
      padding: 1rem;
      display: flex;
      flex-direction: column;
      gap: 0.6rem;
    }
    .upload-card h3 { margin: 0; font-size: 1rem; }
    .muted { margin: 0; color: #475569; font-size: 0.85rem; }
    .doc-meta { font-size: 0.85rem; color: #0f172a; background: #e0f2fe; padding: 0.45rem 0.6rem; border-radius: 6px; }
    .doc-list { margin: 0; padding-left: 1.1rem; font-size: 0.85rem; }
    .quick-links { display: flex; gap: 0.5rem; flex-wrap: wrap; }
  `,
})
export class UpdateJobsComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly api = inject(ApiClientService);

  readonly jobs = signal<UpdateJobSummary[]>([]);
  readonly selectedJob = signal<UpdateJobSummary | null>(null);
  readonly documents = signal<JobDocumentsOverview | null>(null);
  readonly busy = signal(false);
  readonly feedbackMessage = signal('');
  readonly isError = signal(false);

  readonly jobForm = this.fb.nonNullable.group({
    customerCode: ['', Validators.required],
    customerName: ['', Validators.required],
    environmentName: ['', Validators.required],
    environmentType: ['NonProduction' as 'NonProduction' | 'Production', Validators.required],
    customerClassification: ['Unknown' as 'Unknown' | 'ELite' | 'ManagedServices' | 'Other', Validators.required],
    ticketNumber: ['', Validators.required],
    requestedQuarter: ['', Validators.required],
    studioUrl: ['', Validators.required],
    expectedRegionCount: [null as number | null],
  });

  ngOnInit(): void {
    this.loadJobs();
  }

  loadJobs(): void {
    this.api.listJobs().subscribe({
      next: (list) => {
        this.jobs.set(list);
        if (!this.selectedJob() && list.length > 0) {
          this.selectJob(list[0]);
        }
      },
      error: () => {
        this.setFeedback('Could not load jobs from backend API. Ensure GcsAutomation.WebApi is running.', true);
      },
    });
  }

  createJob(): void {
    if (this.jobForm.invalid) return;
    this.busy.set(true);
    const raw = this.jobForm.getRawValue();
    this.api.createJob(raw).subscribe({
      next: (created) => {
        this.busy.set(false);
        this.setFeedback(`Created job ${created.jobReferenceNumber}. You can now upload the Excel tracker and ticket files.`, false);
        this.loadJobs();
        this.selectJob(created);
      },
      error: (err) => {
        this.busy.set(false);
        this.setFeedback(err?.error?.error ?? 'Failed to create update job.', true);
      },
    });
  }

  selectJob(job: UpdateJobSummary): void {
    this.selectedJob.set(job);
    this.api.getJobDocuments(job.id).subscribe({
      next: (overview) => this.documents.set(overview),
      error: () => this.documents.set(null),
    });
  }

  onTrackerSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    const job = this.selectedJob();
    if (!file || !job) return;

    this.api.uploadTracker(job.id, file).subscribe({
      next: (schema) => {
        this.setFeedback(`Tracker '${schema.fileName}' uploaded and inspected (${schema.worksheetCount} worksheets).`, false);
        this.selectJob(job);
      },
      error: (err) => this.setFeedback(err?.error?.error ?? 'Tracker upload failed.', true),
    });
  }

  onTicketsSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const files = input.files ? Array.from(input.files) : [];
    const job = this.selectedJob();
    if (files.length === 0 || !job) return;

    this.api.uploadTickets(job.id, files).subscribe({
      next: (res) => {
        this.setFeedback(`Uploaded ${res.length} ticket attachment(s).`, false);
        this.selectJob(job);
      },
      error: (err) => this.setFeedback(err?.error?.error ?? 'Ticket upload failed.', true),
    });
  }

  onRegionInstructionSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    const job = this.selectedJob();
    if (!file || !job) return;

    this.api.uploadRegionInstructions(job.id, file).subscribe({
      next: (res) => {
        this.setFeedback(`Uploaded Region Instruction workbook '${res.fileName}'.`, false);
        this.selectJob(job);
      },
      error: (err) => this.setFeedback(err?.error?.error ?? 'Region instruction upload failed.', true),
    });
  }

  private setFeedback(message: string, isError: boolean): void {
    this.feedbackMessage.set(message);
    this.isError.set(isError);
  }
}
