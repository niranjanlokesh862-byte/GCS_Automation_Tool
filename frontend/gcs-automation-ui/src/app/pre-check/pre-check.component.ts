import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ApiClientService } from '../core/services/api-client.service';
import { PreCheckSummary, UpdateJobSummary } from '../core/models/workflow.models';
import { StatusBadgeComponent } from '../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-pre-check',
  standalone: true,
  imports: [FormsModule, RouterLink, StatusBadgeComponent],
  templateUrl: './pre-check.component.html',
  styleUrl: './pre-check.component.scss',

})
export class PreCheckComponent implements OnInit {
  private readonly api = inject(ApiClientService);
  private readonly route = inject(ActivatedRoute);

  readonly jobs = signal<UpdateJobSummary[]>([]);
  readonly selectedJobId = signal('');
  readonly summary = signal<PreCheckSummary | null>(null);
  readonly message = signal('');
  readonly isError = signal(false);

  approvalRemarks = '';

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
      next: (s) => this.summary.set(s),
      error: () => this.summary.set(null),
    });
  }

  decide(decision: 'Approved' | 'Declined' | 'Paused'): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;
    this.api.decidePreCheckApproval(jobId, decision, this.approvalRemarks).subscribe({
      next: (s) => {
        this.summary.set(s);
        this.message.set(`Pre-Check decision '${decision}' saved. Job status: ${s.jobStatus}`);
        this.isError.set(false);
      },
      error: (err) => {
        this.message.set(err?.error?.error ?? 'Failed to record Pre-Check decision.');
        this.isError.set(true);
      },
    });
  }

  tone(status?: string): 'neutral' | 'info' | 'success' | 'warning' | 'danger' {
    switch (status) {
      case 'Match':
        return 'success';
      case 'Mismatch':
      case 'Blocked':
        return 'danger';
      case 'PendingReview':
      case 'NotVerified':
        return 'warning';
      default:
        return 'neutral';
    }
  }
}
