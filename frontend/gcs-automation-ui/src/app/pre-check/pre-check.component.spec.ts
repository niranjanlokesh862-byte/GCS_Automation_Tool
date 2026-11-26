import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { ApiClientService } from '../core/services/api-client.service';
import { PreCheckComponent } from './pre-check.component';

describe('PreCheckComponent', () => {
  it('renders Studio version, ChemAdvisor quarter, region mismatch, and special flags', async () => {
    const mockApi = {
      listJobs: () =>
        of([
          {
            id: 'job-pc',
            jobReferenceNumber: 'GCS-PC-001',
            customerName: 'Sample Client',
            customerCode: 'SC',
            environmentType: 'NonProduction',
            customerClassification: 'ELite',
            ticketNumber: 'T-500',
            requestedQuarter: '2026Q4',
            studioUrl: 'https://studio.internal',
            status: 'PausedRegionMismatch',
            createdAtUtc: '2026-11-26T12:00:00Z',
            createdBy: 'dev',
          },
        ]),
      getPreCheckSummary: () =>
        of({
          updateJobId: 'job-pc',
          jobStatus: 'PausedRegionMismatch',
          studioVersion: { detectedVersion: '8.14.2', status: 'Match' },
          chemAdvisor: { detectedQuarterRelease: '2026Q3', status: 'Mismatch' },
          expectedRegionCount: 5,
          detectedGeographicalRegionCount: 3,
          hasRegionMismatch: true,
          japanStatus: 'PendingReview',
          transportationStatus: 'NotApplicable',
          pcnStatus: 'PendingReview',
          pcnDetectedForDeferral: true,
          discoveredRegions: [],
          checks: [],
          requiresEmployeeApproval: true,
        }),
    };

    await TestBed.configureTestingModule({
      imports: [PreCheckComponent],
      providers: [provideRouter([]), { provide: ApiClientService, useValue: mockApi }],
    }).compileComponents();

    const fixture = TestBed.createComponent(PreCheckComponent);
    fixture.detectChanges();
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('8.14.2');
    expect(text).toContain('2026Q3');
    expect(text).toContain('MISMATCH');
    expect(text).toContain('Japan: PendingReview');
    expect(text).toContain('PCN: PendingReview');
  });
});
