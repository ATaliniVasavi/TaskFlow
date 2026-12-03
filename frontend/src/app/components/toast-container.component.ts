import { Component, inject } from '@angular/core';
import { ToastMessage, ToastService, ToastType } from '../services/toast.service';

@Component({
  selector: 'tf-toast-container',
  standalone: true,
  templateUrl: './toast-container.component.html',
  styleUrl: './toast-container.component.css'
})
export class ToastContainerComponent {
  readonly toastService = inject(ToastService);
  readonly messages = this.toastService.messages;
  readonly ToastType = ToastType;

  iconFor(toast: ToastMessage): string {
    return ({
      [ToastType.Success]: '✓',
      [ToastType.Information]: 'i',
      [ToastType.Warning]: '!',
      [ToastType.Error]: '×'
    })[toast.type];
  }
}
