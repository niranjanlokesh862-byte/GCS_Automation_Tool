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
  templateUrl: './template-backup.component.html',
  styleUrl: './template-backup.component.scss',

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
