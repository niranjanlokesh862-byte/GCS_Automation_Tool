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
  template: `
    <div class="tracker-layout">
      <section class="panel">
        <div class="panel-header">
          <div>
            <p class="eyebrow">Module 3 • Dynamic Excel Discovery &amp; Site Preview</p>
            <h2>Excel Tracker Workbook Viewer</h2>
          </div>
          <div class="controls-row">
            <select [value]="selectedJobId()" (change)="onJobChanged($event)" aria-label="Select Update Job">
              <option value="">-- Select Update Job --</option>
              @for (job of jobs(); track job.id) {
                <option [value]="job.id">{{ job.jobReferenceNumber }} — {{ job.customerName }}</option>
              }
            </select>
            @if (selectedJobId()) {
              <label class="upload-btn">
                Upload / Replace Tracker (.xlsx)
                <input type="file" accept=".xlsx" hidden (change)="onTrackerUpload($event)" />
              </label>
            }
          </div>
        </div>

        @if (statusMessage()) {
          <p class="status-msg" [class.error]="isError()">{{ statusMessage() }}</p>
        }

        @if (overview()?.tracker; as tracker) {
          <div class="tracker-meta-bar">
            <div>
              <strong>{{ tracker.fileName }}</strong>
              <span class="meta-detail"> • SHA-256: {{ tracker.sha256Hash.slice(0, 14) }}... • {{ tracker.scanStatus }}</span>
            </div>
            <div class="download-actions">
              <a class="btn-secondary" [href]="downloadUrl(true)" target="_blank" rel="noopener">Download Original</a>
              <a class="btn-secondary" [href]="downloadUrl(false)" target="_blank" rel="noopener">Download Working Copy</a>
            </div>
          </div>

          @if (overview()?.trackerSchema; as schema) {
            <div class="sheet-tabs" role="tablist" aria-label="Discovered Excel Worksheets">
              @for (ws of schema.worksheets; track ws.name) {
                <button
                  type="button"
                  role="tab"
                  class="sheet-tab"
                  [class.active-tab]="activeWorksheetName() === ws.name"
                  (click)="loadWorksheetPreview(ws.name)"
                >
                  <span>{{ ws.name }}</span>
                  @if (ws.visibility !== 'Visible') {
                    <app-status-badge [label]="ws.visibility" tone="warning" />
                  }
                  <small>({{ ws.usedRows }}×{{ ws.usedColumns }}, {{ ws.formulaCount }} fx)</small>
                </button>
              }
            </div>
          }
        } @else if (selectedJobId()) {
          <p class="muted">No Excel tracker uploaded for this job yet. Use the "Upload / Replace Tracker (.xlsx)" button above.</p>
        }
      </section>

      @if (preview(); as sheet) {
        <section class="panel">
          <div class="panel-header">
            <div>
              <p class="eyebrow">Worksheet Inspection • {{ sheet.visibility }}</p>
              <h3>{{ sheet.worksheetName }}</h3>
            </div>
            <div class="sheet-stats">
              <app-status-badge [label]="sheet.totalRows + ' rows × ' + sheet.totalColumns + ' cols'" tone="info" />
              @if (sheet.isTruncated) {
                <app-status-badge label="Preview capped at 100 rows / 35 cols" tone="warning" />
              }
            </div>
          </div>

          @if (sheet.dataValidations.length > 0) {
            <div class="validations-box">
              <strong>Data Validation / Dropdown Rules ({{ sheet.dataValidations.length }}):</strong>
              <ul>
                @for (dv of sheet.dataValidations; track dv.rangeAddress + dv.validationType) {
                  <li>
                    <code>{{ dv.rangeAddress }}</code> — {{ dv.validationType }}
                    @if (dv.formulaOrValues) {
                      <span>: <code>{{ dv.formulaOrValues }}</code></span>
                    }
                  </li>
                }
              </ul>
            </div>
          }

          <div class="excel-grid-wrap">
            <table class="excel-grid">
              <thead>
                <tr>
                  <th class="row-num-col">#</th>
                  @for (cell of sheet.rows[0]?.cells ?? []; track cell.columnLetter) {
                    <th>{{ cell.columnLetter }}</th>
                  }
                </tr>
              </thead>
              <tbody>
                @for (row of sheet.rows; track row.rowNumber) {
                  <tr>
                    <th class="row-num-col">{{ row.rowNumber }}</th>
                    @for (cell of row.cells; track cell.cellAddress) {
                      <td
                        [class.formula-cell]="cell.hasFormula"
                        [title]="cell.hasFormula ? 'Formula: ' + cell.formulaText : cell.cellAddress"
                      >
                        <span>{{ cell.displayValue }}</span>
                        @if (cell.hasFormula) {
                          <sup class="fx-tag">fx</sup>
                        }
                      </td>
                    }
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </section>
      }
    </div>
  `,
  styles: `
    .tracker-layout { display: grid; gap: 1.25rem; }
    .panel {
      background: #ffffff;
      border: 1px solid #cbd5e1;
      border-radius: 12px;
      padding: 1.25rem 1.5rem;
    }
    .panel-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      flex-wrap: wrap;
      gap: 1rem;
      margin-bottom: 1rem;
    }
    .eyebrow {
      margin: 0 0 0.2rem;
      font-size: 0.75rem;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.06em;
      color: #475569;
    }
    h2, h3 { margin: 0; color: #0f172a; }
    .controls-row { display: flex; gap: 0.75rem; flex-wrap: wrap; align-items: center; }
    select {
      padding: 0.5rem 0.75rem;
      border: 1px solid #cbd5e1;
      border-radius: 8px;
      min-width: 260px;
    }
    .upload-btn {
      background: #1d4ed8;
      color: #ffffff;
      padding: 0.52rem 0.95rem;
      border-radius: 8px;
      font-size: 0.86rem;
      font-weight: 600;
      cursor: pointer;
    }
    .status-msg { margin: 0.5rem 0; font-weight: 600; color: #166534; font-size: 0.9rem; }
    .status-msg.error { color: #b91c1c; }
    .tracker-meta-bar {
      display: flex;
      justify-content: space-between;
      align-items: center;
      flex-wrap: wrap;
      gap: 0.75rem;
      background: #f8fafc;
      border: 1px solid #e2e8f0;
      border-radius: 8px;
      padding: 0.75rem 1rem;
      margin-bottom: 1rem;
    }
    .meta-detail { color: #475569; font-size: 0.85rem; }
    .download-actions { display: flex; gap: 0.5rem; }
    .btn-secondary {
      background: #ffffff;
      border: 1px solid #cbd5e1;
      color: #0f172a;
      padding: 0.4rem 0.75rem;
      border-radius: 6px;
      text-decoration: none;
      font-size: 0.84rem;
      font-weight: 600;
    }
    .sheet-tabs { display: flex; flex-wrap: wrap; gap: 0.5rem; }
    .sheet-tab {
      display: inline-flex;
      align-items: center;
      gap: 0.4rem;
      padding: 0.45rem 0.75rem;
      border: 1px solid #cbd5e1;
      border-radius: 8px;
      background: #f8fafc;
      cursor: pointer;
      font-size: 0.85rem;
      font-weight: 600;
    }
    .sheet-tab.active-tab {
      background: #dbeafe;
      border-color: #2563eb;
      color: #1e40af;
    }
    .validations-box {
      background: #fffbeb;
      border: 1px solid #fde68a;
      border-radius: 8px;
      padding: 0.75rem 1rem;
      margin-bottom: 1rem;
      font-size: 0.85rem;
    }
    .validations-box ul { margin: 0.4rem 0 0; padding-left: 1.2rem; }
    .excel-grid-wrap {
      overflow: auto;
      max-height: 560px;
      border: 1px solid #cbd5e1;
      border-radius: 8px;
    }
    .excel-grid {
      border-collapse: collapse;
      width: 100%;
      font-size: 0.82rem;
    }
    .excel-grid th, .excel-grid td {
      border: 1px solid #e2e8f0;
      padding: 0.35rem 0.55rem;
      white-space: nowrap;
      max-width: 260px;
      overflow: hidden;
      text-overflow: ellipsis;
    }
    .excel-grid thead th {
      position: sticky;
      top: 0;
      background: #f1f5f9;
      z-index: 2;
      text-align: center;
    }
    .row-num-col {
      position: sticky;
      left: 0;
      background: #f1f5f9;
      z-index: 1;
      text-align: right;
      min-width: 42px;
      color: #475569;
    }
    .formula-cell { background: #f0fdf4; }
    .fx-tag { color: #15803d; font-weight: 700; margin-left: 3px; }
    .muted { color: #475569; font-size: 0.9rem; }
    .sheet-stats { display: flex; gap: 0.5rem; flex-wrap: wrap; }
  `,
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
