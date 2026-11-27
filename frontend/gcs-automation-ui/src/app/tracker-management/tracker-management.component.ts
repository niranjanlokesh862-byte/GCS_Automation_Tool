import { Component, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { ApiClientService } from '../core/services/api-client.service';
import {
  JobDocumentsOverview,
  UpdateJobSummary,
  WorksheetPreview,
  WorksheetSchema,
} from '../core/models/workflow.models';
import { StatusBadgeComponent } from '../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-tracker-management',
  standalone: true,
  imports: [StatusBadgeComponent],
  templateUrl: './tracker-management.component.html',
  styleUrl: './tracker-management.component.scss',

})
export class TrackerManagementComponent implements OnInit {
  private readonly api = inject(ApiClientService);
  private readonly route = inject(ActivatedRoute);

  readonly jobs = signal<UpdateJobSummary[]>([]);
  readonly selectedJobId = signal('');
  readonly overview = signal<JobDocumentsOverview | null>(null);
  readonly activeWorksheetName = signal('');
  readonly preview = signal<WorksheetPreview | null>(null);
  readonly statusMessage = signal('');
  readonly isError = signal(false);

  ngOnInit(): void {
    const queryJobId = this.route.snapshot.queryParamMap.get('jobId');
    this.api.listJobs().subscribe({
      next: (jobs) => {
        this.jobs.set(jobs);
        const initialId = queryJobId || jobs[0]?.id || '';
        if (initialId) {
          this.loadJobTracker(initialId);
        }
      },
    });
  }

  onJobChanged(event: Event): void {
    const jobId = (event.target as HTMLSelectElement).value;
    if (jobId) {
      this.loadJobTracker(jobId);
    } else {
      this.selectedJobId.set('');
      this.overview.set(null);
      this.preview.set(null);
    }
  }

  onTrackerUpload(event: Event): void {
    const file = (event.target as HTMLInputElement).files?.[0];
    const jobId = this.selectedJobId();
    if (!file || !jobId) return;

    this.api.uploadTracker(jobId, file).subscribe({
      next: (schema) => {
        this.statusMessage.set(`Uploaded '${schema.fileName}' (${schema.worksheetCount} worksheets discovered).`);
        this.isError.set(false);
        this.loadJobTracker(jobId);
      },
      error: (err) => {
        this.statusMessage.set(err?.error?.error ?? 'Tracker upload failed.');
        this.isError.set(true);
      },
    });
  }

  loadJobTracker(jobId: string): void {
    this.selectedJobId.set(jobId);
    this.preview.set(null);
    this.api.getJobDocuments(jobId).subscribe({
      next: (ov) => {
        this.overview.set(ov);
        const firstSheet: WorksheetSchema | undefined = ov.trackerSchema?.worksheets[0];
        if (firstSheet) {
          this.loadWorksheetPreview(firstSheet.name);
        }
      },
      error: () => {
        this.overview.set(null);
      },
    });
  }

  loadWorksheetPreview(sheetName: string): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;
    this.activeWorksheetName.set(sheetName);
    this.api.previewTrackerWorksheet(jobId, sheetName).subscribe({
      next: (p) => this.preview.set(p),
      error: (err) => {
        this.statusMessage.set(err?.error?.error ?? 'Could not load worksheet preview.');
        this.isError.set(true);
      },
    });
  }

  downloadUrl(originalCopy: boolean): string {
    return this.api.getTrackerDownloadUrl(this.selectedJobId(), originalCopy);
  }
}
