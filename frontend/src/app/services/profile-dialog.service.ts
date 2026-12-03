import { Injectable, inject } from '@angular/core';
import { Dialog } from '@angular/cdk/dialog';
import { Observable } from 'rxjs';
import { ProfileEditorData, ProfileEditorDialogComponent, ProfileEditorValue } from '../components/profile-editor-dialog.component';

@Injectable({ providedIn: 'root' })
export class ProfileDialogService {
  private readonly dialog = inject(Dialog);
  open(data: ProfileEditorData): Observable<ProfileEditorValue | undefined> {
    return this.dialog.open<ProfileEditorValue | undefined, ProfileEditorData>(ProfileEditorDialogComponent, {
      data, width: '520px', maxWidth: 'calc(100vw - 32px)', panelClass: 'task-dialog-panel', ariaLabel: 'Profile settings'
    }).closed;
  }
}

