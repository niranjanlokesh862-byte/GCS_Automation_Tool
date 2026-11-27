import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { ApiClientService } from '../core/services/api-client.service';
import {
  PendingApproval,
  SubformatResyncSummary,
  UpdateJobSummary,
} from '../core/models/workflow.models';
import { StatusBadgeComponent } from '../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-subformat-resync',
  standalone: true,
  imports: [FormsModule, StatusBadgeComponent],
  templateUrl: './subformat-resync.component.html',
  styleUrl: './subformat-resync.component.scss',

})
export class SubformatResyncComponent implements OnInit {
  private readonly api = inject(ApiClientService);
  private readonly route = inject(ActivatedRoute);

  readonly jobs = signal<UpdateJobSummary[]>([]);
  readonly selectedJobId = signal('');
  readonly summary = signal<SubformatResyncSummary | null>(null);
  readonly pendingApprovals = signal<PendingApproval[]>([]);
  readonly message = signal('');
  readonly isError = signal(false);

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
      this.pendingApprovals.set([]);
      return;
    }
    this.refresh(jobId);
  }

  initializeQueue(): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;
    this.api.initializeSubformatQueue(jobId).subscribe({
      next: (s) => {
        this.summary.set(s);
        this.message.set('Initialized standard non-Japan Subformat resync queue.');
        this.isError.set(false);
      },
      error: (err) => {
        this.message.set(err?.error?.error ?? 'Failed to initialize Subformat queue.');
        this.isError.set(true);
      },
    });
  }

  decideForceResyncFromUi(ap: PendingApproval, decision: 'Approved' | 'Declined' | 'Paused'): void {
    const jobId = this.selectedJobId();
    const s = this.summary();
    if (!jobId || !s) return;

    const target = s.records.find((r) => ap.relatedStudioRecord?.includes(r.regionCode));
    if (!target) return;

    this.api.decideForceResync(jobId, target.id, decision).subscribe({
      next: () => {
        this.message.set(`Force Resync decision '${decision}' recorded.`);
        this.isError.set(false);
        this.refresh(jobId);
      },
      error: (err) => {
        this.message.set(err?.error?.error ?? 'Failed to record Force Resync decision.');
        this.isError.set(true);
      },
    });
  }

  continueCheckpoint(approvalId: string, decision: 'Approved' | 'Declined' | 'Paused'): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;
    this.api.continueSubformatCheckpoint(jobId, approvalId, decision).subscribe({
      next: () => {
        this.message.set(`Checkpoint '${decision}' recorded.`);
        this.isError.set(false);
        this.refresh(jobId);
      },
      error: (err) => {
        this.message.set(err?.error?.error ?? 'Failed to continue checkpoint.');
        this.isError.set(true);
      },
    });
  }

  private refresh(jobId: string): void {
    this.api.getSubformatSummary(jobId).subscribe({
      next: (s) => this.summary.set(s),
      error: () => this.summary.set(null),
    });
    this.api.listPendingApprovals(jobId).subscribe({
      next: (list) => this.pendingApprovals.set(list),
      error: () => this.pendingApprovals.set([]),
    });
  }

  statusTone(status: string): 'neutral' | 'info' | 'success' | 'warning' | 'danger' {
    switch (status) {
      case 'Completed':
        return 'success';
      case 'WaitingApproval':
      case 'Deferred':
        return 'warning';
      case 'Blocked':
      case 'Failed':
        return 'danger';
      case 'InProgress':
        return 'info';
      default:
        return 'neutral';
    }
  }
}
