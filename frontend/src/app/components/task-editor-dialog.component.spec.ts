import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { describe, expect, it, vi } from 'vitest';
import { ProjectStatus } from '../models/taskflow.models';
import { TaskFlowApiService } from '../services/taskflow-api.service';
import { ToastService } from '../services/toast.service';
import { TaskEditorDialogComponent } from './task-editor-dialog.component';

describe('TaskEditorDialogComponent', () => {
  it('shows a toast when project member loading fails', async () => {
    const api = {
      members: vi.fn().mockReturnValue({ subscribe: (observer: { error: (error: unknown) => void }) =>
        observer.error(new HttpErrorResponse({ status: 503, error: { message: 'Member list is unavailable.' } })) })
    };
    const toast = new ToastService();

    await TestBed.configureTestingModule({
      imports: [TaskEditorDialogComponent],
      providers: [
        { provide: DIALOG_DATA, useValue: { projects: [{ id: 1, name: 'Demo', managerId: 7, managerName: 'Manager', status: ProjectStatus.Active, taskCount: 0, completedTaskCount: 0 }], canManage: true, manageableProjectIds: [1] } },
        { provide: DialogRef, useValue: { close: vi.fn() } },
        { provide: TaskFlowApiService, useValue: api },
        { provide: ToastService, useValue: toast }
      ]
    }).compileComponents();

    const fixture = TestBed.createComponent(TaskEditorDialogComponent);
    fixture.detectChanges();

    expect(api.members).toHaveBeenCalledWith(1);
    expect(toast.messages()[0]?.message).toContain('Member list is unavailable.');
    toast.dismiss(toast.messages()[0].id);
    fixture.destroy();
  });
});
