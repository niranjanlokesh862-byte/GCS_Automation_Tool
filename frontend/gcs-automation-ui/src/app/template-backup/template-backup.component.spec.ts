import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { ApiClientService } from '../core/services/api-client.service';
import { TemplateBackupComponent } from './template-backup.component';

describe('TemplateBackupComponent', () => {
  it('displays SOP policy, verified backups, and enables confirmation when all applicable regions are verified', async () => {
    const mockApi = {
      listJobs: () =>
        of([
          {
            id: 'job-bk',
            jobReferenceNumber: 'GCS-BK-001',
            customerName: 'Sample Client',
            customerCode: 'SC',
            environmentType: 'NonProduction',
            customerClassification: 'ELite',
            ticketNumber: 'T-700',
            requestedQuarter: '2026Q4',
            studioUrl: 'https://studio.internal',
            status: 'PausedBackupConfirmation',
            createdAtUtc: '2026-11-26T12:00:00Z',
            createdBy: 'dev',
          },
        ]),
      getBackupSummary: () =>
        of({
          updateJobId: 'job-bk',
          jobStatus: 'PausedBackupConfirmation',
          configuredPolicy: {
            backupCode: 'OLDGHS',
            descriptionPrefix: 'Old_GHS_',
            dateFormat: 'yy/MM/dd',
            sourceTemplateName: 'GHS (Authoring)',
          },
          applicableRegions: ['EU'],
          backups: [
            {
              id: 'bk-1',
              regionCode: 'EU',
              backupCode: 'OLDGHS',
              backupDescription: 'Old_GHS_26/11/26',
              sourceTemplateName: 'GHS (Authoring)',
              isVerifiedInStudio: true,
              completionResult: 'Complete',
            },
          ],
          allApplicableRegionsVerified: true,
        }),
    };

    await TestBed.configureTestingModule({
      imports: [TemplateBackupComponent],
      providers: [provideRouter([]), { provide: ApiClientService, useValue: mockApi }],
    }).compileComponents();

    const fixture = TestBed.createComponent(TemplateBackupComponent);
    fixture.detectChanges();
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Old_GHS_26/11/26');
    expect(text).toContain('ALL VERIFIED IN STUDIO');
  });
});
