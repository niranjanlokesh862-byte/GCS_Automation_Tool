import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiClientService } from '../core/services/api-client.service';
import { StatusBadgeComponent } from '../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [RouterLink, StatusBadgeComponent],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss',

})
export class DashboardComponent implements OnInit {
  private readonly api = inject(ApiClientService);

  readonly apiStatus = signal('Standalone Preview');
  readonly apiToneLabel = signal('Connect WebApi in Phase 2');
  readonly apiTone = signal<'info' | 'success' | 'warning'>('info');

  ngOnInit(): void {
    this.api.getHealth().subscribe({
      next: (health) => {
        this.apiStatus.set(health.status);
        this.apiToneLabel.set(health.service);
        this.apiTone.set('success');
      },
      error: () => {
        this.apiStatus.set('API Offline');
        this.apiToneLabel.set('Start GcsAutomation.WebApi');
        this.apiTone.set('warning');
      },
    });
  }
}
