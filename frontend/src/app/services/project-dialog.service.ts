import { Injectable, inject } from '@angular/core';
import { Dialog } from '@angular/cdk/dialog';
import { Observable } from 'rxjs';
import { ProjectEditorData, ProjectEditorDialogComponent, ProjectEditorValue } from '../components/project-editor-dialog.component';

@Injectable({ providedIn: 'root' })
export class ProjectDialogService {
  private readonly dialog = inject(Dialog);
  open(data: ProjectEditorData): Observable<ProjectEditorValue | undefined> {
    return this.dialog.open<ProjectEditorValue | undefined, ProjectEditorData>(ProjectEditorDialogComponent, {
      data, width: '600px', maxWidth: 'calc(100vw - 32px)', panelClass: 'task-dialog-panel',
      ariaLabel: data.project ? 'Edit project' : 'Add project'
    }).closed;
  }
}

