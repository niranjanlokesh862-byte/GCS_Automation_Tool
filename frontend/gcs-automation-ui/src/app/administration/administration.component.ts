import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiClientService } from '../core/services/api-client.service';
import { WorkflowConfigurationItem } from '../core/models/workflow.models';
import { StatusBadgeComponent } from '../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-administration',
  standalone: true,
  imports: [FormsModule, StatusBadgeComponent],
  template: `
    <div class="admin-layout">
      <section class="panel">
        <div class="panel-header">
          <div>
            <p class="eyebrow">Centralized Governance • Zero Hardcoded Business Data</p>
            <h2>Business-Rule &amp; Studio Policy Configuration</h2>
          </div>
          <button type="button" class="btn-secondary" (click)="load()">Refresh</button>
        </div>

        @if (message()) {
          <p class="msg" [class.error]="isError()">{{ message() }}</p>
        }

        <div class="config-form">
          <label>
            Category
            <select [(ngModel)]="category">
              <option value="StudioAllowlist">StudioAllowlist</option>
              <option value="QuarterDefinitions">QuarterDefinitions</option>
              <option value="RegionCategoryMappings">RegionCategoryMappings</option>
              <option value="BackupSopConfig">BackupSopConfig</option>
              <option value="TrackerMappings">TrackerMappings</option>
              <option value="PcnOrderingPolicy">PcnOrderingPolicy</option>
              <option value="JapanSopPolicy">JapanSopPolicy</option>
              <option value="StudioSelectors">StudioSelectors</option>
            </select>
          </label>
          <label>
            Config Key *
            <input type="text" [(ngModel)]="configKey" placeholder="e.g. DefaultPolicy / ApprovedOrder" />
          </label>
          <label class="full-span">
            JSON Value *
            <textarea rows="3" [(ngModel)]="configValueJson" placeholder='{"key":"value"}'></textarea>
          </label>
          <label class="full-span">
            Description
            <input type="text" [(ngModel)]="description" placeholder="Optional policy note" />
          </label>
          <div class="full-span">
            <button type="button" class="btn-primary" [disabled]="!configKey.trim() || !configValueJson.trim()" (click)="save()">
              Save Configuration
            </button>
          </div>
        </div>

        <div class="table-wrap">
          <table class="data-table">
            <thead>
              <tr>
                <th>Category</th>
                <th>Key</th>
                <th>JSON Value</th>
                <th>Status</th>
              </tr>
            </thead>
            <tbody>
              @for (item of configs(); track item.id) {
                <tr>
                  <td><strong>{{ item.category }}</strong></td>
                  <td>{{ item.configKey }}</td>
                  <td><code>{{ item.configValueJson }}</code></td>
                  <td><app-status-badge [label]="item.isActive ? 'Active' : 'Inactive'" tone="success" /></td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </section>
    </div>
  `,
  styles: `
    .admin-layout { display: grid; gap: 1.25rem; }
    .panel { background: #ffffff; border: 1px solid #cbd5e1; border-radius: 12px; padding: 1.25rem 1.5rem; }
    .panel-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1rem; }
    .eyebrow { margin: 0 0 0.2rem; font-size: 0.75rem; font-weight: 700; text-transform: uppercase; letter-spacing: 0.06em; color: #475569; }
    h2 { margin: 0; color: #0f172a; }
    .config-form { display: grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap: 0.85rem; margin-bottom: 1.25rem; }
    .config-form label { display: flex; flex-direction: column; gap: 0.3rem; font-size: 0.85rem; font-weight: 600; color: #334155; }
    .config-form input, .config-form select, .config-form textarea { padding: 0.48rem 0.65rem; border: 1px solid #cbd5e1; border-radius: 8px; font-size: 0.88rem; }
    .full-span { grid-column: 1 / -1; }
    .btn-primary, .btn-secondary { border-radius: 8px; font-weight: 600; font-size: 0.84rem; padding: 0.48rem 0.9rem; cursor: pointer; border: none; }
    .btn-primary { background: #1d4ed8; color: #ffffff; }
    .btn-primary:disabled { opacity: 0.55; cursor: not-allowed; }
    .btn-secondary { background: #f1f5f9; border: 1px solid #cbd5e1; color: #0f172a; }
    .table-wrap { overflow-x: auto; }
    .data-table { width: 100%; border-collapse: collapse; font-size: 0.84rem; }
    .data-table th, .data-table td { padding: 0.5rem 0.65rem; border-bottom: 1px solid #e2e8f0; text-align: left; }
    .msg { font-weight: 600; color: #166534; }
    .msg.error { color: #b91c1c; }
  `,
})
export class AdministrationComponent implements OnInit {
  private readonly api = inject(ApiClientService);

  readonly configs = signal<WorkflowConfigurationItem[]>([]);
  readonly message = signal('');
  readonly isError = signal(false);

  category = 'StudioAllowlist';
  configKey = '';
  configValueJson = '';
  description = '';

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.api.listConfigurations().subscribe({
      next: (list) => this.configs.set(list),
    });
  }

  save(): void {
    this.api
      .upsertConfiguration({
        category: this.category,
        configKey: this.configKey,
        configValueJson: this.configValueJson,
        description: this.description,
        isActive: true,
      })
      .subscribe({
        next: () => {
          this.message.set(`Saved ${this.category}/${this.configKey}.`);
          this.isError.set(false);
          this.load();
        },
        error: (err) => {
          this.message.set(err?.error?.error ?? 'Failed to save configuration (Administrator role required).');
          this.isError.set(true);
        },
      });
  }
}
