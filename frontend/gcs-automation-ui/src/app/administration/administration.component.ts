import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiClientService } from '../core/services/api-client.service';
import { WorkflowConfigurationItem } from '../core/models/workflow.models';
import { StatusBadgeComponent } from '../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-administration',
  standalone: true,
  imports: [FormsModule, StatusBadgeComponent],
  templateUrl: './administration.component.html',
  styleUrl: './administration.component.scss',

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
