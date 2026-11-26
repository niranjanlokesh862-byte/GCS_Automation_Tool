import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { ApiClientService } from '../core/services/api-client.service';
import { ReportsComponent } from './reports.component';

describe('ReportsComponent', () => {
  it('renders job summary, region completion table, pending/blocked report, and audit history', async () => {
    const mockApi = {
      listJobs: () =>
        of([
          {
            id: 'job-rpt',
            jobReferenceNumber: 'GCS-RPT-001',
            customerName: 'Sample Corp',
            customerCode: 'ACME',
            environmentType: 'NonProduction',
            customerClassification: 'ELite',
            ticketNumber: 'INC-101',
            requestedQuarter: '2026Q4',
            studioUrl: 'https://studio.internal',
            status: 'FinalApprovalPending',
            createdAtUtc: '2026-11-26T12:00:00Z',
            createdBy: 'dev',
          },
        ]),
      getReportPackage: () =>
        of({
          jobSummary: {
            updateJobId: 'job-rpt',
            jobReferenceNumber: 'GCS-RPT-001',
            customerName: 'Sample Corp',
            customerCode: 'ACME',
            environmentType: 'NonProduction',
            customerClassification: 'ELite',
            ticketNumber: 'INC-101',
            requestedQuarter: '2026Q4',
            studioUrl: 'https://studio.internal',
            jobStatus: 'FinalApprovalPending',
            createdAtUtc: '2026-11-26T12:00:00Z',
            hasCompletedTrackerCopy: true,
            completedTrackerFileName: 'Completed_tracker.xlsx',
          },
          regionReport: [
            {
              regionOrCategory: 'EU',
              category: 'Geographical',
              backupVerified: true,
              subformatProgress: 'Complete (4/4)',
              ruleGroupProgress: 'Complete (1/1)',
              notes: '',
            },
          ],
          subformatReport: [],
          ruleGroupReport: [],
          pendingAndBlockedItems: [
            {
              sourceArea: 'Japan',
              itemName: 'Japan',
              status: 'NotProcessed',
              reason: 'NOT_PROCESSED — EXPLICIT JAPAN INSTRUCTION REQUIRED',
            },
          ],
          evidenceIndex: [],
          auditHistory: [
            {
              id: 'aud-1',
              correlationId: 'corr-1',
              eventType: 'JobCreated',
              actorIdentity: 'op',
              entityName: 'UpdateJob',
              summary: 'Created job',
              occurredAtUtc: '2026-11-26T12:00:00Z',
            },
          ],
        }),
      getAuditCsvUrl: (jobId: string) => `/api/jobs/${jobId}/reports/audit-export`,
    };

    await TestBed.configureTestingModule({
      imports: [ReportsComponent],
      providers: [provideRouter([]), { provide: ApiClientService, useValue: mockApi }],
    }).compileComponents();

    const fixture = TestBed.createComponent(ReportsComponent);
    fixture.detectChanges();
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Completed_tracker.xlsx');
    expect(text).toContain('Pending / Blocked Items Report');
    expect(text).toContain('JobCreated');
  });
});
