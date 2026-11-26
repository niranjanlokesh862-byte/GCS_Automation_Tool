import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { ApiClientService } from '../core/services/api-client.service';
import { RuleGroupResyncComponent } from './rule-group-resync.component';

describe('RuleGroupResyncComponent', () => {
  it('renders PCN conflict banner, Rule Group categories, and region continuation gate', async () => {
    const mockApi = {
      listJobs: () =>
        of([
          {
            id: 'job-rg',
            jobReferenceNumber: 'GCS-RG-001',
            customerName: 'Sample Client',
            customerCode: 'SC',
            environmentType: 'NonProduction',
            customerClassification: 'ELite',
            ticketNumber: 'T-900',
            requestedQuarter: '2026Q4',
            studioUrl: 'https://studio.internal',
            status: 'PausedRegionApproval',
            createdAtUtc: '2026-11-26T12:00:00Z',
            createdBy: 'dev',
          },
        ]),
      getRuleGroupSummary: () =>
        of({
          updateJobId: 'job-rg',
          jobStatus: 'PausedRegionApproval',
          orderedRegionsAndCategories: ['EU', 'Transportation'],
          activeRegionOrCategory: 'EU',
          hasPcnOrderConflict: true,
          pcnConflictMessage: 'Ticket PCN order requires authorized review.',
          deferredPcnSubformatsReadyForPcnStep: false,
          records: [
            {
              id: 'rg-1',
              regionOrCategoryName: 'EU',
              category: 'Regional',
              ruleGroupName: 'EU Standard Rules',
              executionOrder: 1,
              importStatus: 'Complete',
              finalAction: 'No Change',
              stepStatus: 'Completed',
            },
          ],
          allCompleted: false,
        }),
      listPendingApprovals: () =>
        of([
          {
            id: 'ap-rg',
            updateJobId: 'job-rg',
            approvalType: 'RegionCompletionContinuation',
            promptTitle: 'EU Rule Group Complete',
            promptMessage: 'EU Rule Groups have been resynced. Employee approval required before proceeding.',
            requestedBy: 'op',
            requestedAtUtc: '2026-11-26T12:05:00Z',
            decision: 'Pending',
            relatedStudioRecord: 'EU',
          },
        ]),
    };

    await TestBed.configureTestingModule({
      imports: [RuleGroupResyncComponent],
      providers: [provideRouter([]), { provide: ApiClientService, useValue: mockApi }],
    }).compileComponents();

    const fixture = TestBed.createComponent(RuleGroupResyncComponent);
    fixture.detectChanges();
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('PCN Synchronization Order Conflict Detected');
    expect(text).toContain('EU Standard Rules');
    expect(text).toContain('Approve Next Region');
  });
});
