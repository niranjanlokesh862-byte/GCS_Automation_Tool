import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiClientService } from '../core/services/api-client.service';
import { PendingApproval } from '../core/models/workflow.models';
import { StatusBadgeComponent } from '../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-approvals',
  standalone: true,
  imports: [FormsModule, StatusBadgeComponent],
  template: `
    <div class="approvals-layout">
      <section class="panel">
        <div class="panel-header">
          <div>
            <p class="eyebrow">Module 11 • Human Approval &amp; Notification Engine</p>
            <h2>Approvals Inbox &amp; Decision History</h2>
          </div>
          <button type="button" class="btn-secondary" (click)="refresh()">Refresh</button>
        </div>

        @if (message()) {
          <p class="msg" [class.error]="isError()">{{ message() }}</p>
        }

        <h3>Pending Checkpoints ({{ pending().length }})</h3>
        @if (pending().length === 0) {
          <p class="muted">No pending approvals. Workflows never auto-approve on timeout.</p>
        } @else {
          <div class="cards-list">
            @for (ap of pending(); track ap.id) {
              <article class="approval-card">
                <div class="card-top">
                  <strong>{{ ap.promptTitle }}</strong>
                  <app-status-badge [label]="ap.approvalType" tone="warning" />
                </div>
                <p>{{ ap.promptMessage }}</p>
                <small class="muted">Record: {{ ap.relatedStudioRecord || '-' }} • Requested by {{ ap.requestedBy }}</small>
                <div class="decision-row">
                  <input type="text" [(ngModel)]="remarks[ap.id]" placeholder="Employee remarks" />
                  <button type="button" class="btn-primary" (click)="decide(ap.id, 'Approved')">Approve</button>
                  <button type="button" class="btn-secondary" (click)="decide(ap.id, 'Paused')">Pause</button>
                  <button type="button" class="btn-danger" (click)="decide(ap.id, 'Declined')">Decline</button>
                </div>
              </article>
            }
          </div>
        }
      </section>

      <section class="panel">
        <h3>Audit Decision History</h3>
        <div class="table-wrap">
          <table class="data-table">
            <thead>
              <tr>
                <th>Type</th>
                <th>Prompt</th>
                <th>Decision</th>
                <th>Decided By</th>
                <th>Remarks</th>
                <th>Timestamp</th>
              </tr>
            </thead>
            <tbody>
              @for (h of history(); track h.id) {
                <tr>
                  <td>{{ h.approvalType }}</td>
                  <td>{{ h.promptTitle }}</td>
                  <td><app-status-badge [label]="h.decision" [tone]="tone(h.decision)" /></td>
                  <td>{{ h.decidedBy || '-' }}</td>
                  <td>{{ h.employeeRemarks || '-' }}</td>
                  <td>{{ h.decidedAtUtc || h.requestedAtUtc }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </section>
    </div>
  `,
  styles: `
    .approvals-layout { display: grid; gap: 1.25rem; }
    .panel { background: #ffffff; border: 1px solid #cbd5e1; border-radius: 12px; padding: 1.25rem 1.5rem; }
    .panel-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1rem; }
    .eyebrow { margin: 0 0 0.2rem; font-size: 0.75rem; font-weight: 700; text-transform: uppercase; letter-spacing: 0.06em; color: #475569; }
    h2, h3 { margin: 0 0 0.6rem; color: #0f172a; }
    .cards-list { display: grid; gap: 0.85rem; }
    .approval-card { background: #fffbeb; border: 1px solid #fde68a; border-radius: 10px; padding: 0.9rem 1rem; display: flex; flex-direction: column; gap: 0.45rem; }
    .card-top { display: flex; justify-content: space-between; align-items: center; gap: 0.5rem; }
    .decision-row { display: flex; gap: 0.5rem; flex-wrap: wrap; margin-top: 0.35rem; }
    .decision-row input { flex: 1; min-width: 180px; padding: 0.45rem 0.65rem; border: 1px solid #cbd5e1; border-radius: 8px; }
    .btn-primary, .btn-secondary, .btn-danger { border-radius: 8px; font-weight: 600; font-size: 0.84rem; padding: 0.45rem 0.85rem; cursor: pointer; border: none; }
    .btn-primary { background: #1d4ed8; color: #ffffff; }
    .btn-secondary { background: #f1f5f9; border: 1px solid #cbd5e1; color: #0f172a; }
    .btn-danger { background: #dc2626; color: #ffffff; }
    .table-wrap { overflow-x: auto; }
    .data-table { width: 100%; border-collapse: collapse; font-size: 0.85rem; }
    .data-table th, .data-table td { padding: 0.5rem 0.65rem; border-bottom: 1px solid #e2e8f0; text-align: left; }
    .msg { font-weight: 600; color: #166534; }
    .msg.error { color: #b91c1c; }
    .muted { color: #475569; font-size: 0.86rem; }
  `,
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
