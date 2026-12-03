import { Injectable, inject } from '@angular/core';
import { Dialog } from '@angular/cdk/dialog';
import { Observable } from 'rxjs';
import { ConfirmDialogComponent, ConfirmDialogData } from '../components/confirm-dialog.component';

@Injectable({ providedIn: 'root' })
export class ConfirmDialogService {
  private readonly dialog = inject(Dialog);

  open(data: ConfirmDialogData): Observable<boolean | undefined> {
    return this.dialog.open<boolean, ConfirmDialogData>(ConfirmDialogComponent, {
      data,
      width: '440px',
      maxWidth: 'calc(100vw - 32px)',
      panelClass: 'task-dialog-panel',
      ariaLabel: data.title
    }).closed;
  }
}

