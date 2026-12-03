import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { Project, ProjectMember, TaskItem, TaskPriority, TaskStatus } from '../models/taskflow.models';
import { TaskFlowApiService } from '../services/taskflow-api.service';
import { ToastService } from '../services/toast.service';
import { AuthService } from '../services/auth.service';

export interface TaskEditorData { projects: Project[]; canManage: boolean; manageableProjectIds?: number[]; task?: TaskItem; selectedProjectId?: number | ''; }
export interface TaskEditorValue { title: string; projectId: number; description?: string; assigneeId?: number; status: TaskStatus; priority: TaskPriority; dueDate?: string; }

@Component({
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './task-editor-dialog.component.html',
  styleUrl: './task-editor-dialog.component.css'
})
export class TaskEditorDialogComponent {
  readonly data = inject<TaskEditorData>(DIALOG_DATA);
  readonly ref = inject<DialogRef<TaskEditorValue | undefined>>(DialogRef);
  private readonly api = inject(TaskFlowApiService);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder);
  readonly members = signal<ProjectMember[]>([]);
  readonly priorities: TaskPriority[] = Object.values(TaskPriority);
  readonly statuses = [{value:TaskStatus.Todo,label:'To do'},{value:TaskStatus.InProgress,label:'In progress'},{value:TaskStatus.InReview,label:'In review'},{value:TaskStatus.Completed,label:'Completed'}];
  readonly form = this.fb.nonNullable.group({
    title: [this.data.task?.title ?? '', [Validators.required, Validators.maxLength(240)]],
    projectId: [this.data.task?.projectId ?? this.data.selectedProjectId ?? this.data.projects[0]?.id ?? '', Validators.required],
    description: [this.data.task?.description ?? '', Validators.maxLength(8000)],
    assigneeId: [this.data.task?.assigneeId ?? ''],
    status: [this.data.task?.status ?? TaskStatus.Todo],
    priority: [this.data.task?.priority ?? TaskPriority.Medium],
    dueDate: [this.data.task?.dueDate ?? '']
  });
  private loadedProjectId: number | '' = typeof this.form.controls.projectId.value === 'number' ? this.form.controls.projectId.value : '';
  constructor() { this.loadMembers(this.loadedProjectId); }
  get canManageSelection(): boolean { const value = this.form.controls.projectId.value; return this.data.canManage && typeof value === 'number' && (!this.data.manageableProjectIds || this.data.manageableProjectIds.includes(value)); }
  loadMembers(projectId: number | string): void {
    const numericProjectId = typeof projectId === 'number' ? projectId : Number(projectId);
    const nextProjectId = Number.isInteger(numericProjectId) && numericProjectId > 0 ? numericProjectId : '';
    if (nextProjectId !== this.loadedProjectId) this.form.controls.assigneeId.setValue('');
    this.loadedProjectId = nextProjectId;
    if (nextProjectId === '' || !this.canManageSelection) { this.members.set([]); return; }
    this.api.members(nextProjectId).subscribe({
      next: members => this.members.set(members),
      error: error => {
        this.members.set([]);
        this.toast.error(`Could not load project members. ${AuthService.errorMessage(error)}`);
      }
    });
  }
  submit(): void {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    const value = this.form.getRawValue();
    const projectId = Number(value.projectId);
    if (!Number.isInteger(projectId) || projectId <= 0) return;
    const assigneeId = Number(value.assigneeId);
    this.ref.close({title:value.title.trim(), projectId, description:value.description.trim() || undefined,
      assigneeId:this.canManageSelection && Number.isInteger(assigneeId) && assigneeId > 0 ? assigneeId : undefined,
      status:this.canManageSelection ? value.status : TaskStatus.Todo, priority:value.priority, dueDate:value.dueDate || undefined});
  }
}



