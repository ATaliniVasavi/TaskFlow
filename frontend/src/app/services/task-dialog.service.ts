import { Injectable, inject } from '@angular/core';
import { Dialog } from '@angular/cdk/dialog';
import { Observable } from 'rxjs';
import { TaskEditorData, TaskEditorDialogComponent, TaskEditorValue } from '../components/task-editor-dialog.component';

@Injectable({providedIn: 'root'})
export class TaskDialogService {
  private readonly dialog = inject(Dialog);
  open(data: TaskEditorData): Observable<TaskEditorValue | undefined> {
    return this.dialog.open<TaskEditorValue | undefined, TaskEditorData>(TaskEditorDialogComponent, {
      data, width: '600px', maxWidth: 'calc(100vw - 32px)', panelClass: 'task-dialog-panel',
      ariaLabel: data.task ? 'Edit task' : 'Add task'
    }).closed;
  }
}

