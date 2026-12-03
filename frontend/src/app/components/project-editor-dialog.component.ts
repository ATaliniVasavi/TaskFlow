import { Component, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { Project, ProjectManager, ProjectStatus } from '../models/taskflow.models';

export interface ProjectEditorData { isAdmin: boolean; managers: ProjectManager[]; project?: Project; }
export interface ProjectEditorValue { name: string; description?: string; managerId?: number; deadline?: string; status: ProjectStatus; }

@Component({
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './project-editor-dialog.component.html',
  styleUrl: './project-editor-dialog.component.css'
})
export class ProjectEditorDialogComponent {
  readonly data = inject<ProjectEditorData>(DIALOG_DATA);
  readonly ref = inject<DialogRef<ProjectEditorValue | undefined>>(DialogRef);
  private readonly fb = inject(FormBuilder);
  readonly statuses = Object.values(ProjectStatus);
  readonly form = this.fb.nonNullable.group({
    name: [this.data.project?.name ?? '', [Validators.required, Validators.maxLength(200)]],
    description: [this.data.project?.description ?? '', Validators.maxLength(4000)],
    managerId: [this.data.project?.managerId ?? '', this.data.isAdmin ? Validators.required : []],
    deadline: [this.data.project?.deadline ?? ''],
    status: [this.data.project?.status ?? ProjectStatus.Active]
  });

  submit(): void {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    const value = this.form.getRawValue();
    const managerId = Number(value.managerId);
    this.ref.close({ name: value.name.trim(), description: value.description.trim() || undefined,
      managerId: this.data.isAdmin && Number.isInteger(managerId) && managerId > 0 ? managerId : undefined,
      deadline: value.deadline || undefined, status: value.status });
  }
}



