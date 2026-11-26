import { Injectable, OnDestroy, signal } from '@angular/core';
import { WorkflowNotification } from '../models/workflow.models';

/**
 * Lightweight SignalR v1 JSON protocol client over standard browser WebSockets.
 * Connects to /hubs/workflow without requiring external npm packages.
 */
@Injectable({ providedIn: 'root' })
export class WorkflowHubService implements OnDestroy {
  private socket: WebSocket | null = null;
  private readonly recordSeparator = '\u001e';

  readonly connected = signal(false);
  readonly latestNotification = signal<WorkflowNotification | null>(null);

  connect(jobId?: string): void {
    if (typeof window === 'undefined' || typeof WebSocket === 'undefined') {
      return;
    }

    this.disconnect();
    const protocol = window.location.protocol === 'https:' ? 'wss:' : 'ws:';
    const wsUrl = `${protocol}//${window.location.host}/hubs/workflow`;

    try {
      const ws = new WebSocket(wsUrl);
      this.socket = ws;

      ws.onopen = () => {
        ws.send(JSON.stringify({ protocol: 'json', version: 1 }) + this.recordSeparator);
        this.connected.set(true);
        if (jobId) {
          ws.send(
            JSON.stringify({
              type: 1,
              target: 'JoinJobGroup',
              arguments: [jobId],
            }) + this.recordSeparator,
          );
        }
      };

      ws.onmessage = (event) => {
        const frames = String(event.data).split(this.recordSeparator).filter(Boolean);
        for (const frame of frames) {
          try {
            const parsed = JSON.parse(frame) as { type?: number; target?: string; arguments?: unknown[] };
            if (parsed.type === 1 && (parsed.target === 'JobUpdated' || parsed.target === 'DashboardUpdated')) {
              const payload = parsed.arguments?.[0] as WorkflowNotification | undefined;
              if (payload) {
                this.latestNotification.set(payload);
              }
            }
          } catch {
            // Ignore malformed or handshake keep-alive frames.
          }
        }
      };

      ws.onclose = () => this.connected.set(false);
      ws.onerror = () => this.connected.set(false);
    } catch {
      this.connected.set(false);
    }
  }

  disconnect(): void {
    if (this.socket) {
      this.socket.close();
      this.socket = null;
    }
    this.connected.set(false);
  }

  ngOnDestroy(): void {
    this.disconnect();
  }
}
