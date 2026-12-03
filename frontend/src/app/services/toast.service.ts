import { Injectable, signal } from '@angular/core';

export enum ToastType {
  Success = 'success',
  Information = 'information',
  Warning = 'warning',
  Error = 'error'
}

export interface ToastMessage {
  id: number;
  type: ToastType;
  message: string;
}

@Injectable({ providedIn: 'root' })
export class ToastService {
  readonly messages = signal<ToastMessage[]>([]);
  private nextId = 0;
  private readonly timers = new Map<number, ReturnType<typeof setTimeout>>();

  success(message: string): void { this.show(ToastType.Success, message); }
  info(message: string): void { this.show(ToastType.Information, message); }
  warning(message: string): void { this.show(ToastType.Warning, message); }
  error(message: string): void { this.show(ToastType.Error, message, 7000); }

  dismiss(id: number): void {
    const timer = this.timers.get(id);
    if (timer) clearTimeout(timer);
    this.timers.delete(id);
    this.messages.update(items => items.filter(item => item.id !== id));
  }

  private show(type: ToastType, message: string, duration = 4500): void {
    const id = ++this.nextId;
    this.messages.update(items => [...items, { id, type, message }]);
    this.timers.set(id, setTimeout(() => this.dismiss(id), duration));
  }
}
