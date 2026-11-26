import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { ApiClientService } from '../core/services/api-client.service';
import { SubformatResyncComponent } from './subformat-resync.component';

describe('SubformatResyncComponent', () => {
  it('displays Force Resync prompt, standard order items, and PCN deferral badge', async () => {
    const mockApi = {
      listJobs: () =>
        of([
          {
            id: 'job-sf',
            jobReferenceNumber: 'GCS-SF-001',
            customerName: 'Sample Client',
            customerCode: 'SC',
            environmentType: 'NonProduction',
            customerClassification: 'ELite',
            ticketNumber: 'T-800',
            requestedQuarter: '2026Q4',
            studioUrl: 'https://studio.internal',
            status: 'PausedForceResyncApproval',
            createdAtUtc: '2026-11-26T12:00:00Z',
            createdBy: 'dev',
          },
        ]),
      getSubformatSummary: () =>
        of({
          updateJobId: 'job-sf',
          jobStatus: 'PausedForceResyncApproval',
          standardRegions: ['EU'],
          activeRegion: 'EU',
          records: [
            {
              id: 'rec-1',
              regionCode: 'EU',
              itemType: 'Supplement',
              itemDescription: 'Supplement',
              executionOrder: 1,
              initialAction: 'No Change',
              isPresentInStudio: true,
              isDeferredForRuleGroup: false,
              stepStatus: 'WaitingApproval',
            },
          ],
          deferredPcnRecords: [
            {
              id: 'rec-pcn',
              regionCode: 'PCN',
              itemType: 'PcnSubformat',
              itemDescription: 'PCND',
              executionOrder: 1,
              isPresentInStudio: true,
              isDeferredForRuleGroup: true,
              stepStatus: 'Deferred',
            },
          ],
          allStandardRegionsCompleted: false,
        }),
      listPendingApprovals: () =>
        of([
          {
            id: 'ap-1',
            updateJobId: 'job-sf',
            approvalType: 'ForceResync',
            promptTitle: 'Force Resync Approval — EU Supplement',
            promptMessage: 'This item is currently showing No Change. Do you want to proceed with Force Resync?',
            requestedBy: 'op',
            requestedAtUtc: '2026-11-26T12:05:00Z',
            decision: 'Pending',
            relatedStudioRecord: 'EU:Supplement',
          },
        ]),
    };

    await TestBed.configureTestingModule({
      imports: [SubformatResyncComponent],
      providers: [provideRouter([]), { provide: ApiClientService, useValue: mockApi }],
    }).compileComponents();

    const fixture = TestBed.createComponent(SubformatResyncComponent);
    fixture.detectChanges();
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Approve Force Resync');
    expect(text).toContain('PCN Deferred Until After Rule Group: 1');
    expect(text).toContain('Supplement');
  });
});
