import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiClientService } from '../core/services/api-client.service';
import { PendingApproval } from '../core/models/workflow.models';
import { StatusBadgeComponent } from '../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-approvals',
  standalone: true,
  imports: [FormsModule, StatusBadgeComponent],
  templateUrl: './approvals.component.html',
  styleUrl: './approvals.component.scss',

})
export class ApprovalsComponent implements OnInit {
  private readonly api = inject(ApiClientService);

  readonly pending = signal<PendingApproval[]>([]);
  readonly history = signal<PendingApproval[]>([]);
  readonly message = signal('');
  readonly isError = signal(false);

  remarks: Record<string, string> = {};

  ngOnInit(): void {
    this.refresh();
  }

  refresh(): void {
    this.api.listPendingApprovals().subscribe({ next: (items) => this.pending.set(items) });
    this.api.listApprovalHistory().subscribe({ next: (items) => this.history.set(items) });
  }

  decide(id: string, decision: 'Approved' | 'Declined' | 'Paused'): void {
    this.api.decideApproval(id, decision, this.remarks[id]).subscribe({
      next: () => {
        this.message.set(`Decision '${decision}' recorded.`);
        this.isError.set(false);
        this.refresh();
      },
      error: (err) => {
        this.message.set(err?.error?.error ?? 'Failed to record decision.');
        this.isError.set(true);
      },
    });
  }

  tone(decision: string): 'neutral' | 'success' | 'warning' | 'danger' {
    switch (decision) {
      case 'Approved':
        return 'success';
      case 'Declined':
        return 'danger';
      case 'Pending':
      case 'Paused':
        return 'warning';
      default:
        return 'neutral';
    }
  }
}
