import { Component, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

interface NavItem {
  label: string;
  route: string;
}

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {
  protected readonly title = signal('GCS Automation Tool');

  protected readonly navItems: NavItem[] = [
    { label: 'Dashboard', route: '/dashboard' },
    { label: 'Update Jobs', route: '/update-jobs' },
    { label: 'Ticket Analysis', route: '/ticket-analysis' },
    { label: 'Tracker Management', route: '/tracker-management' },
    { label: 'Studio Connection', route: '/studio-connection' },
    { label: 'Pre-Check', route: '/pre-check' },
    { label: 'Region Discovery', route: '/region-management' },
    { label: 'Template Backup', route: '/template-backup' },
    { label: 'Subformat Resync', route: '/subformat-resync' },
    { label: 'Rule Group Resync', route: '/rule-group-resync' },
    { label: 'Japan Workflow', route: '/japan-workflow' },
    { label: 'Approvals', route: '/approvals' },
    { label: 'Evidence', route: '/evidence' },
    { label: 'Reports & Audit', route: '/reports' },
    { label: 'Administration', route: '/administration' },
  ];
}
