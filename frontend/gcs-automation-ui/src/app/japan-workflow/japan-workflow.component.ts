import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { ApiClientService } from '../core/services/api-client.service';
import {
  JapanWorkflowStatus,
  PendingApproval,
  UpdateJobSummary,
} from '../core/models/workflow.models';
import { StatusBadgeComponent } from '../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-japan-workflow',
  standalone: true,
  imports: [FormsModule, StatusBadgeComponent],
  templateUrl: './japan-workflow.component.html',
  styleUrl: './japan-workflow.component.scss',

})
export class JapanWorkflowComponent implements OnInit {
  private readonly api = inject(ApiClientService);
  private readonly route = inject(ActivatedRoute);

  readonly jobs = signal<UpdateJobSummary[]>([]);
  readonly selectedJobId = signal('');
  readonly status = signal<JapanWorkflowStatus | null>(null);
  readonly japanApproval = signal<PendingApproval | null>(null);
  readonly message = signal('');
  readonly isError = signal(false);

  explicitInstructions = '';
  includesDestructiveCleanup = false;
  verifiedBackupConfirmed = false;
  studioPermissionConfirmed = false;
  decisionRemarks = '';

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
      this.status.set(null);
      this.japanApproval.set(null);
      return;
    }
    this.refresh(jobId);
  }

  submitInstruction(): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;
    this.api
      .submitJapanInstruction(
        jobId,
        this.explicitInstructions,
        this.includesDestructiveCleanup,
        this.verifiedBackupConfirmed,
        this.studioPermissionConfirmed,
      )
      .subscribe({
        next: (st) => {
          this.status.set(st);
          this.message.set('Explicit Japan instruction submitted for authorization.');
          this.isError.set(false);
          this.refresh(jobId);
        },
        error: (err) => {
          this.message.set(err?.error?.error ?? 'Japan instruction submission blocked.');
          this.isError.set(true);
        },
      });
  }

  leaveNotProcessed(): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;
    this.api
      .decideJapanWorkflow(
        jobId,
        this.japanApproval()?.id ?? '00000000-0000-0000-0000-000000000000',
        'Declined',
        true,
        false,
        false,
        'No explicit Japan instruction supplied',
      )
      .subscribe({
        next: (st) => {
          this.status.set(st);
          this.message.set(st.japanStatusLabel);
          this.isError.set(false);
          this.refresh(jobId);
        },
      });
  }

  decide(approvalId: string, decision: 'Approved' | 'Declined'): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;
    this.api
      .decideJapanWorkflow(
        jobId,
        approvalId,
        decision,
        false,
        this.verifiedBackupConfirmed,
        this.studioPermissionConfirmed,
        this.decisionRemarks,
      )
      .subscribe({
        next: (st) => {
          this.status.set(st);
          this.message.set(`Japan decision '${decision}' recorded: ${st.japanStatusLabel}`);
          this.isError.set(false);
          this.refresh(jobId);
        },
        error: (err) => {
          this.message.set(err?.error?.error ?? 'Authorization blocked by Japan safety gates.');
          this.isError.set(true);
        },
      });
  }

  private refresh(jobId: string): void {
    this.api.getJapanStatus(jobId).subscribe({
      next: (s) => this.status.set(s),
      error: () => this.status.set(null),
    });
    this.api.listPendingApprovals(jobId).subscribe({
      next: (list) => {
        const match = list.find((a) => a.approvalType === 'JapanSpecificInstruction') ?? null;
        this.japanApproval.set(match);
      },
      error: () => this.japanApproval.set(null),
    });
  }
}
