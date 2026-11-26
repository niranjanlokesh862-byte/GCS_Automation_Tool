import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { ApiClientService } from '../core/services/api-client.service';
import { JapanWorkflowComponent } from './japan-workflow.component';

describe('JapanWorkflowComponent', () => {
  it('displays NOT_PROCESSED isolation status and destructive safety checklist', async () => {
    const mockApi = {
      listJobs: () =>
        of([
          {
            id: 'job-jp',
            jobReferenceNumber: 'GCS-JP-001',
            customerName: 'Sample Client',
            customerCode: 'SC',
            environmentType: 'NonProduction',
            customerClassification: 'ELite',
            ticketNumber: 'T-950',
            requestedQuarter: '2026Q4',
            studioUrl: 'https://studio.internal',
            status: 'JapanReviewRequired',
            createdAtUtc: '2026-11-26T12:00:00Z',
            createdBy: 'dev',
          },
        ]),
      getJapanStatus: () =>
        of({
          updateJobId: 'job-jp',
          jobStatus: 'JapanReviewRequired',
          japanDetectedInStudio: true,
          detectedJapanEntries: ['Subformat from GCS: Japan'],
          japanStatusLabel: 'NOT_PROCESSED — EXPLICIT JAPAN INSTRUCTION REQUIRED',
          stepStatus: 'NotProcessedExplicitInstructionRequired',
          hasApprovedJapanSop: false,
          destructiveCleanupRequested: false,
          destructiveGatesSatisfied: false,
        }),
      listPendingApprovals: () => of([]),
    };

    await TestBed.configureTestingModule({
      imports: [JapanWorkflowComponent],
      providers: [provideRouter([]), { provide: ApiClientService, useValue: mockApi }],
    }).compileComponents();

    const fixture = TestBed.createComponent(JapanWorkflowComponent);
    fixture.detectChanges();
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('NOT_PROCESSED — EXPLICIT JAPAN INSTRUCTION REQUIRED');
    expect(text).toContain('Japan SOP Missing');
  });
});
