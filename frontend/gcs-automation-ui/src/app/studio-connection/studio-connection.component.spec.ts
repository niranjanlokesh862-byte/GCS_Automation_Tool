import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { ApiClientService } from '../core/services/api-client.service';
import { WorkflowHubService } from '../core/services/workflow-hub.service';
import { StudioConnectionComponent } from './studio-connection.component';

describe('StudioConnectionComponent', () => {
  it('displays manual MFA pause gate and confirms MFA completion', async () => {
    const mockApi = {
      listJobs: () =>
        of([
          {
            id: 'job-mfa',
            jobReferenceNumber: 'GCS-MFA-001',
            customerName: 'Test Client',
            customerCode: 'TC01',
            environmentType: 'NonProduction',
            customerClassification: 'ELite',
            ticketNumber: 'T-200',
            requestedQuarter: 'Q4',
            studioUrl: 'https://studio.internal',
            status: 'PausedForMfa',
            createdAtUtc: '2026-11-26T12:00:00Z',
            createdBy: 'dev',
          },
        ]),
      getStudioSessionStatus: () =>
        of({
          id: 'sess-1',
          updateJobId: 'job-mfa',
          targetStudioUrl: 'https://studio.internal',
          sessionState: 'AwaitingMfa',
          mfaRequired: true,
          startedAtUtc: '2026-11-26T12:05:00Z',
          jobStatus: 'PausedForMfa',
        }),
      confirmStudioMfa: () =>
        of({
          id: 'sess-1',
          updateJobId: 'job-mfa',
          targetStudioUrl: 'https://studio.internal',
          sessionState: 'Authenticated',
          mfaRequired: true,
          startedAtUtc: '2026-11-26T12:05:00Z',
          mfaCompletedAtUtc: '2026-11-26T12:06:00Z',
          jobStatus: 'PreCheckRunning',
        }),
    };

    const mockHub = {
      connected: signal(false),
      latestNotification: signal(null),
      connect: () => undefined,
      disconnect: () => undefined,
    };

    await TestBed.configureTestingModule({
      imports: [StudioConnectionComponent],
      providers: [
        provideRouter([]),
        { provide: ApiClientService, useValue: mockApi },
        { provide: WorkflowHubService, useValue: mockHub },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(StudioConnectionComponent);
    fixture.detectChanges();
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Manual MFA Pause Active');
    expect(text).toContain('AwaitingMfa');

    fixture.componentInstance.confirmMfa();
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent ?? '').toContain('Authenticated');
  });
});
