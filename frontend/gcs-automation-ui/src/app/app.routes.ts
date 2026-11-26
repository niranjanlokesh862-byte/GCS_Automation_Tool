import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
  {
    path: 'dashboard',
    loadComponent: () =>
      import('./dashboard/dashboard.component').then((m) => m.DashboardComponent),
  },
  {
    path: 'update-jobs',
    loadComponent: () =>
      import('./update-jobs/update-jobs.component').then((m) => m.UpdateJobsComponent),
  },
  {
    path: 'ticket-analysis',
    loadComponent: () =>
      import('./ticket-analysis/ticket-analysis.component').then((m) => m.TicketAnalysisComponent),
  },
  {
    path: 'tracker-management',
    loadComponent: () =>
      import('./tracker-management/tracker-management.component').then((m) => m.TrackerManagementComponent),
  },
  {
    path: 'region-management',
    loadComponent: () =>
      import('./region-management/region-management.component').then((m) => m.RegionManagementComponent),
  },
  {
    path: 'studio-connection',
    loadComponent: () =>
      import('./studio-connection/studio-connection.component').then((m) => m.StudioConnectionComponent),
  },
  {
    path: 'pre-check',
    loadComponent: () =>
      import('./pre-check/pre-check.component').then((m) => m.PreCheckComponent),
  },
  {
    path: 'template-backup',
    loadComponent: () =>
      import('./template-backup/template-backup.component').then((m) => m.TemplateBackupComponent),
  },
  {
    path: 'subformat-resync',
    loadComponent: () =>
      import('./subformat-resync/subformat-resync.component').then((m) => m.SubformatResyncComponent),
  },
  {
    path: 'rule-group-resync',
    loadComponent: () =>
      import('./rule-group-resync/rule-group-resync.component').then((m) => m.RuleGroupResyncComponent),
  },
  {
    path: 'japan-workflow',
    loadComponent: () =>
      import('./japan-workflow/japan-workflow.component').then((m) => m.JapanWorkflowComponent),
  },
  {
    path: 'approvals',
    loadComponent: () =>
      import('./approvals/approvals.component').then((m) => m.ApprovalsComponent),
  },
  {
    path: 'evidence',
    loadComponent: () =>
      import('./evidence/evidence.component').then((m) => m.EvidenceComponent),
  },
  {
    path: 'reports',
    loadComponent: () =>
      import('./reports/reports.component').then((m) => m.ReportsComponent),
  },
  {
    path: 'administration',
    loadComponent: () =>
      import('./administration/administration.component').then((m) => m.AdministrationComponent),
  },
  { path: '**', redirectTo: 'dashboard' },
];
