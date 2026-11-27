import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { ApiClientService } from '../core/services/api-client.service';
import {
  PendingApproval,
  RuleGroupResyncSummary,
  UpdateJobSummary,
} from '../core/models/workflow.models';
import { StatusBadgeComponent } from '../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-rule-group-resync',
  standalone: true,
  imports: [FormsModule, StatusBadgeComponent],
  templateUrl: './rule-group-resync.component.html',
  styleUrl: './rule-group-resync.component.scss',

})
export class RuleGroupResyncComponent implements OnInit {
  private readonly api = inject(ApiClientService);
  private readonly route = inject(ActivatedRoute);

  readonly jobs = signal<UpdateJobSummary[]>([]);
  readonly selectedJobId = signal('');
  readonly summary = signal<RuleGroupResyncSummary | null>(null);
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
    this.api.initializeRuleGroupQueue(jobId).subscribe({
      next: (s) => {
        this.summary.set(s);
        this.message.set('Initialized Rule Group queue (Japan excluded).');
        this.isError.set(false);
        this.refresh(jobId);
      },
      error: (err) => {
        this.message.set(err?.error?.error ?? 'Failed to initialize Rule Group queue.');
        this.isError.set(true);
      },
    });
  }

  decideForce(ap: PendingApproval, decision: 'Approved' | 'Declined'): void {
    const jobId = this.selectedJobId();
    const s = this.summary();
    if (!jobId || !s) return;
    const rec = s.records.find((r) => ap.relatedStudioRecord?.includes(r.ruleGroupName));
    if (!rec) return;

    this.api.decideRuleGroupForceResync(jobId, rec.id, decision).subscribe({
      next: () => {
        this.message.set(`Force Resync decision '${decision}' saved.`);
        this.isError.set(false);
        this.refresh(jobId);
      },
    });
  }

  continueRegion(approvalId: string, decision: 'Approved' | 'Declined'): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;
    this.api.continueRuleGroupRegion(jobId, approvalId, decision).subscribe({
      next: () => {
        this.message.set(`Region continuation '${decision}' recorded.`);
        this.isError.set(false);
        this.refresh(jobId);
      },
    });
  }

  private refresh(jobId: string): void {
    this.api.getRuleGroupSummary(jobId).subscribe({
      next: (s) => this.summary.set(s),
      error: () => this.summary.set(null),
    });
    this.api.listPendingApprovals(jobId).subscribe({
      next: (list) => this.pendingApprovals.set(list),
      error: () => this.pendingApprovals.set([]),
    });
  }

  tone(status: string): 'neutral' | 'info' | 'success' | 'warning' | 'danger' {
    switch (status) {
      case 'Completed':
        return 'success';
      case 'WaitingApproval':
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
