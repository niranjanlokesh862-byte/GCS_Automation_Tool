import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { ApiClientService } from '../core/services/api-client.service';
import { TrackerManagementComponent } from './tracker-management.component';

describe('TrackerManagementComponent', () => {
  it('renders discovered worksheets including hidden sheets and preview cells', async () => {
    const mockApi = {
      listJobs: () =>
        of([
          {
            id: 'job-1',
            jobReferenceNumber: 'GCS-20261126-TEST',
            customerName: 'Sample Client',
            customerCode: 'SC01',
            environmentType: 'NonProduction',
            customerClassification: 'ELite',
            ticketNumber: 'T-100',
            requestedQuarter: 'Q4',
            studioUrl: 'https://studio.internal',
            status: 'DocumentsUploaded',
            createdAtUtc: '2026-11-26T12:00:00Z',
            createdBy: 'dev',
          },
        ]),
      getJobDocuments: () =>
        of({
          updateJobId: 'job-1',
          tickets: [],
          tracker: {
            id: 'trk-1',
            category: 'Tracker',
            fileName: 'Customer_Tracker.xlsx',
            fileSizeBytes: 12345,
            sha256Hash: 'abcdef1234567890abcdef',
            scanStatus: 'Clean',
            isOriginalImmutable: true,
            uploadedAtUtc: '2026-11-26T12:00:00Z',
          },
          trackerSchema: {
            fileName: 'Customer_Tracker.xlsx',
            worksheetCount: 2,
            worksheets: [
              {
                name: 'Tracker',
                visibility: 'Visible',
                usedRows: 2,
                usedColumns: 2,
                headerRowNumber: 1,
                headers: ['Jurisdiction', 'Status'],
                formulaCount: 1,
                dataValidations: [],
              },
              {
                name: '_lists',
                visibility: 'Hidden',
                usedRows: 3,
                usedColumns: 1,
                headerRowNumber: 1,
                headers: ['Values'],
                formulaCount: 0,
                dataValidations: [],
              },
            ],
          },
        }),
      previewTrackerWorksheet: () =>
        of({
          worksheetName: 'Tracker',
          visibility: 'Visible',
          totalRows: 2,
          totalColumns: 2,
          isTruncated: false,
          headers: ['Jurisdiction', 'Status'],
          dataValidations: [],
          rows: [
            {
              rowNumber: 1,
              cells: [
                { columnLetter: 'A', cellAddress: 'A1', displayValue: 'Jurisdiction', hasFormula: false },
                { columnLetter: 'B', cellAddress: 'B1', displayValue: 'Status', hasFormula: false },
              ],
            },
          ],
        }),
      getTrackerDownloadUrl: (jobId: string, original: boolean) =>
        `/api/jobs/${jobId}/tracker/${original ? 'download-original' : 'download-working'}`,
    };

    await TestBed.configureTestingModule({
      imports: [TrackerManagementComponent],
      providers: [provideRouter([]), { provide: ApiClientService, useValue: mockApi }],
    }).compileComponents();

    const fixture = TestBed.createComponent(TrackerManagementComponent);
    fixture.detectChanges();
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Customer_Tracker.xlsx');
    expect(text).toContain('_lists');
    expect(text).toContain('Hidden');
    expect(text).toContain('Jurisdiction');
  });
});
