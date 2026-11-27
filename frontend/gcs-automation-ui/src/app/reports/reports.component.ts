import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiClientService } from '../core/services/api-client.service';
import { JobReportPackage, UpdateJobSummary } from '../core/models/workflow.models';
import { StatusBadgeComponent } from '../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-reports',
  standalone: true,
  imports: [FormsModule, StatusBadgeComponent],
  templateUrl: './reports.component.html',
  styleUrl: './reports.component.scss',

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
