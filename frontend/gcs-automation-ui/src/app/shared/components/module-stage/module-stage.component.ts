import { Component, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { StatusBadgeComponent } from '../status-badge/status-badge.component';

@Component({
  selector: 'app-module-stage',
  standalone: true,
  imports: [StatusBadgeComponent],
  templateUrl: './module-stage.component.html',
  styleUrl: './module-stage.component.scss',

})
export class ModuleStageComponent {
  private readonly route = inject(ActivatedRoute);
  readonly title = (this.route.snapshot.data['title'] as string) ?? 'Workflow Module';
  readonly phaseLabel = (this.route.snapshot.data['phase'] as string) ?? 'Planned Phase';
  readonly statusLabel = (this.route.snapshot.data['status'] as string) ?? 'Foundation Ready';
  readonly description =
    (this.route.snapshot.data['description'] as string) ??
    'This enterprise feature module is wired into the Angular 21 shell and awaits its implementation phase.';
}
