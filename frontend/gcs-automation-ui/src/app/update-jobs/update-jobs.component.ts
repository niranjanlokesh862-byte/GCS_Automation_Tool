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
  templateUrl: './update-jobs.component.html',
  styleUrl: './update-jobs.component.scss',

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
