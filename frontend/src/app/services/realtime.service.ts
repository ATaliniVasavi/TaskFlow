import { Injectable, inject } from '@angular/core';
import { HubConnection, HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr';
import { Subject } from 'rxjs';
import { AuthService } from './auth.service';
import { NotificationItem } from '../models/taskflow.models';
import { environment } from '../../environments/environment';

export interface TaskChangedEvent { projectId: number; taskId: number; action: 'created' | 'updated' | 'deleted'; }

@Injectable({ providedIn: 'root' })
export class RealtimeService {
  private readonly auth = inject(AuthService);
  private connection?: HubConnection;
  readonly notifications = new Subject<NotificationItem>();
  readonly taskChanges = new Subject<TaskChangedEvent>();

  connect(): void {
    if (this.connection) return;
    this.connection = new HubConnectionBuilder()
      .withUrl(`${environment.signalRBaseUrl}/hubs/notifications`, {
        accessTokenFactory: () => this.auth.accessToken ?? ''
      })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    this.connection.on('NotificationReceived', (notification: NotificationItem) => this.notifications.next(notification));
    this.connection.on('TaskChanged', (change: TaskChangedEvent) => this.taskChanges.next(change));
    this.startWithRetry(this.connection);
  }

  disconnect(): void {
    const connection = this.connection;
    this.connection = undefined;
    if (connection) void connection.stop();
  }

  private startWithRetry(connection: HubConnection): void {
    void connection.start().catch(error => {
      if (this.connection !== connection) return;
      console.warn('TaskFlow live updates are unavailable; retrying shortly.', error);
      window.setTimeout(() => {
        if (this.connection === connection && connection.state === HubConnectionState.Disconnected)
          this.startWithRetry(connection);
      }, 5_000);
    });
  }
}


