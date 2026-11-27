import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { ApiClientService } from '../core/services/api-client.service';
import { PreCheckSummary, UpdateJobSummary } from '../core/models/workflow.models';
import { StatusBadgeComponent } from '../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-region-management',
  standalone: true,
  imports: [FormsModule, StatusBadgeComponent],
  templateUrl: './region-management.component.html',
  styleUrl: './region-management.component.scss',

})
export class RegionManagementComponent implements OnInit {
  private readonly api = inject(ApiClientService);
  private readonly route = inject(ActivatedRoute);

  readonly jobs = signal<UpdateJobSummary[]>([]);
  readonly selectedJobId = signal('');
  readonly summary = signal<PreCheckSummary | null>(null);
  readonly message = signal('');
  readonly isError = signal(false);

  categoryEdits: Record<string, string> = {};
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
    this.api.getPreCheckSummary(jobId).subscribe({
      next: (s) => this.applySummary(s),
      error: () => this.summary.set(null),
    });
  }

  confirmRegions(): void {
    const jobId = this.selectedJobId();
    const s = this.summary();
    if (!jobId || !s) return;

    const overrides = s.discoveredRegions.map((r) => ({
      regionDiscoveryId: r.id,
      category: this.categoryEdits[r.id] ?? r.category,
      confirm: true,
    }));

    this.api.confirmRegions(jobId, overrides, this.remarks).subscribe({
      next: (updated) => {
        this.applySummary(updated);
        this.message.set('Studio region list confirmed.');
        this.isError.set(false);
      },
      error: (err) => {
        this.message.set(err?.error?.error ?? 'Failed to confirm regions.');
        this.isError.set(true);
      },
    });
  }

  private applySummary(s: PreCheckSummary): void {
    this.summary.set(s);
    const edits: Record<string, string> = {};
    for (const r of s.discoveredRegions) {
      edits[r.id] = r.category;
    }
    this.categoryEdits = edits;
  }
}
