import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { ApiClientService } from '../core/services/api-client.service';
import {
  TicketAnalysisSummary,
  UpdateJobSummary,
} from '../core/models/workflow.models';
import { StatusBadgeComponent } from '../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-ticket-analysis',
  standalone: true,
  imports: [FormsModule, StatusBadgeComponent],
  templateUrl: './ticket-analysis.component.html',
  styleUrl: './ticket-analysis.component.scss',

})
export class TicketAnalysisComponent implements OnInit {
  private readonly api = inject(ApiClientService);
  private readonly route = inject(ActivatedRoute);

  readonly jobs = signal<UpdateJobSummary[]>([]);
  readonly selectedJobId = signal('');
  readonly summary = signal<TicketAnalysisSummary | null>(null);
  readonly message = signal('');
  readonly isError = signal(false);

  confirmedEdits: Record<string, string> = {};
  selectedClassification = 'Unknown';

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

  onJobSelected(jobId: string): void {
    this.selectedJobId.set(jobId);
    const job = this.jobs().find((j) => j.id === jobId);
    if (job) {
      this.selectedClassification = job.customerClassification;
    }
    if (!jobId) {
      this.summary.set(null);
      return;
    }
    this.api.getTicketFields(jobId).subscribe({
      next: (s) => this.applySummary(s),
      error: () => this.summary.set(null),
    });
  }

  runAnalysis(): void {
    const jobId = this.selectedJobId();
    if (!jobId) return;
    this.api.analyzeTickets(jobId).subscribe({
      next: (s) => {
        this.applySummary(s);
        this.message.set(`Extracted ${s.totalFields} field(s). Please verify values below.`);
        this.isError.set(false);
      },
      error: (err) => {
        this.message.set(err?.error?.error ?? 'Ticket analysis failed.');
        this.isError.set(true);
      },
    });
  }

  confirmAll(): void {
    const jobId = this.selectedJobId();
    const s = this.summary();
    if (!jobId || !s) return;

    const confirmations = s.fields
      .map((f) => ({
        fieldId: f.id,
        confirmedValue: (this.confirmedEdits[f.id] ?? '').trim(),
      }))
      .filter((c) => c.confirmedValue.length > 0);

    this.api.confirmTicketFields(jobId, this.selectedClassification, confirmations).subscribe({
      next: (updated) => {
        this.applySummary(updated);
        this.message.set(`Confirmed! Current job status: ${updated.jobStatus}`);
        this.isError.set(false);
      },
      error: (err) => {
        this.message.set(err?.error?.error ?? 'Could not confirm ticket fields.');
        this.isError.set(true);
      },
    });
  }

  private applySummary(s: TicketAnalysisSummary): void {
    this.summary.set(s);
    const edits: Record<string, string> = {};
    for (const f of s.fields) {
      edits[f.id] = f.confirmedValue ?? f.extractedValue ?? '';
    }
    this.confirmedEdits = edits;
  }
}
