import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiClientService } from '../core/services/api-client.service';
import { EvidenceIndexItem, UpdateJobSummary } from '../core/models/workflow.models';
import { StatusBadgeComponent } from '../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-evidence',
  standalone: true,
  imports: [FormsModule, StatusBadgeComponent],
  templateUrl: './evidence.component.html',
  styleUrl: './evidence.component.scss',

})
export class EvidenceComponent implements OnInit {
  private readonly api = inject(ApiClientService);

  readonly jobs = signal<UpdateJobSummary[]>([]);
  readonly selectedJobId = signal('');
  readonly items = signal<EvidenceIndexItem[]>([]);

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
      this.items.set([]);
      return;
    }
    this.api.listEvidence(jobId).subscribe({
      next: (list) => this.items.set(list),
      error: () => this.items.set([]),
    });
  }

  fileUrl(evidenceId: string): string {
    return this.api.getEvidenceFileUrl(this.selectedJobId(), evidenceId);
  }
}
