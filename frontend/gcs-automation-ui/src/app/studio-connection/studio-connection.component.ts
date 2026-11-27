import { Component, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { ApiClientService } from '../core/services/api-client.service';
import { WorkflowHubService } from '../core/services/workflow-hub.service';
import {
  StudioSessionStatus,
  StudioUrlValidationResult,
  UpdateJobSummary,
} from '../core/models/workflow.models';
import { StatusBadgeComponent } from '../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-studio-connection',
  standalone: true,
  imports: [FormsModule, StatusBadgeComponent],
  templateUrl: './studio-connection.component.html',
  styleUrl: './studio-connection.component.scss',

})
export class StudioConnectionComponent implements OnInit, OnDestroy {
  private readonly api = inject(ApiClientService);
  private readonly route = inject(ActivatedRoute);
  readonly hub = inject(WorkflowHubService);

  readonly jobs = signal<UpdateJobSummary[]>([]);
  readonly selectedJobId = signal('');
  readonly selectedJob = signal<UpdateJobSummary | null>(null);
  readonly urlCheck = signal<StudioUrlValidationResult | null>(null);
  readonly session = signal<StudioSessionStatus | null>(null);
  readonly feedback = signal('');
  readonly isError = signal(false);

  studioUrl = '';
  username = '';
  password = '';
  mfaRemarks = '';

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

  ngOnDestroy(): void {
    this.hub.disconnect();
  }

  onJobSelected(jobId: string): void {
    this.selectedJobId.set(jobId);
    const job = this.jobs().find((j) => j.id === jobId) ?? null;
    this.selectedJob.set(job);
    this.urlCheck.set(null);
    this.feedback.set('');

    if (job) {
      this.studioUrl = job.studioUrl;
      this.hub.connect(job.id);
      this.api.getStudioSessionStatus(job.id).subscribe({
        next: (s) => this.session.set(s),
        error: () => this.session.set(null),
      });
    } else {
      this.session.set(null);
      this.hub.disconnect();
    }
  }

  canSubmitConnect(): boolean {
    return (
      Boolean(this.selectedJobId()) &&
      this.studioUrl.trim().length > 0 &&
      this.username.trim().length > 0 &&
      this.password.length > 0
    );
  }

  validateUrl(): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;
    this.api.validateStudioUrl(jobId, this.studioUrl).subscribe({
      next: (res) => {
        this.urlCheck.set(res);
        this.feedback.set(res.isAllowed ? 'Studio URL passed allowlist & SSRF checks.' : (res.rejectionReason ?? 'Blocked'));
        this.isError.set(!res.isAllowed);
      },
      error: () => {
        this.feedback.set('Failed to validate Studio URL.');
        this.isError.set(true);
      },
    });
  }

  connect(): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;

    const pw = this.password;
    this.password = ''; // Clear password from component state immediately on submit.

    this.api.connectStudio(jobId, this.studioUrl, this.username, pw).subscribe({
      next: (s) => {
        this.session.set(s);
        this.feedback.set('Studio session initialized with volatile protected credentials.');
        this.isError.set(false);
      },
      error: (err) => {
        this.feedback.set(err?.error?.error ?? 'Studio connection failed.');
        this.isError.set(true);
      },
    });
  }

  confirmMfa(): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;
    this.api.confirmStudioMfa(jobId, this.mfaRemarks).subscribe({
      next: (s) => {
        this.session.set(s);
        this.feedback.set('MFA completion confirmed. Studio access is authenticated.');
        this.isError.set(false);
      },
      error: (err) => {
        this.feedback.set(err?.error?.error ?? 'Failed to confirm MFA.');
        this.isError.set(true);
      },
    });
  }

  disconnect(): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;
    this.api.disconnectStudio(jobId, 'Employee requested disconnect').subscribe({
      next: (s) => {
        this.session.set(s);
        this.feedback.set('Studio session closed and volatile credentials cleared.');
        this.isError.set(false);
      },
      error: (err) => {
        this.feedback.set(err?.error?.error ?? 'Failed to disconnect session.');
        this.isError.set(true);
      },
    });
  }

  sessionTone(state: string): 'neutral' | 'info' | 'success' | 'warning' | 'danger' {
    switch (state) {
      case 'Authenticated':
        return 'success';
      case 'AwaitingMfa':
        return 'warning';
      case 'Failed':
        return 'danger';
      case 'Initialized':
        return 'info';
      default:
        return 'neutral';
    }
  }
}
