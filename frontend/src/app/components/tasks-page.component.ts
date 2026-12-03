import { Component, EventEmitter, Input, Output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CdkDrag, CdkDragDrop, CdkDropList, CdkDropListGroup } from '@angular/cdk/drag-drop';
import { Page, Project, ProjectMember, TaskItem, TaskPriority, TaskSort, TaskStatus, TaskViewMode } from '../models/taskflow.models';

@Component({
  selector: 'tf-tasks-page',
  standalone: true,
  imports: [FormsModule, CdkDropListGroup, CdkDropList, CdkDrag],
  templateUrl: './tasks-page.component.html',
  styleUrl: './tasks-page.component.css'
})
export class TasksPageComponent {
  @Input() projects: Project[] = [];
  @Input() assignees: ProjectMember[] = [];
  @Input() tasks: TaskItem[] = [];
  @Input() pageData: Page<TaskItem> | null = null;
  @Input() page = 1;
  @Input() viewMode: TaskViewMode = TaskViewMode.Board;
  @Input() selectedProjectId: number | '' = '';
  @Input() assigneeId: number | '' = '';
  @Input() status: TaskStatus | '' = '';
  @Input() priority: TaskPriority | '' = '';
  @Input() sort: TaskSort = TaskSort.DueDate;
  @Input() canWrite = false;
  @Input() currentUserId: number | undefined;
  @Input() openTaskMenuId: number | null = null;
  @Input() canManageTask: (task: TaskItem) => boolean = () => false;
  @Input() canDeleteTask: (task: TaskItem) => boolean = () => false;
  @Output() viewModeChange = new EventEmitter<TaskViewMode>();
  @Output() projectChange = new EventEmitter<number | ''>();
  @Output() assigneeChange = new EventEmitter<number | ''>();
  @Output() statusChange = new EventEmitter<TaskStatus | ''>();
  @Output() priorityChange = new EventEmitter<TaskPriority | ''>();
  @Output() sortChange = new EventEmitter<TaskSort>();
  @Output() taskDrop = new EventEmitter<{ event: CdkDragDrop<TaskItem[]>; status: TaskStatus }>();
  @Output() taskMenuToggle = new EventEmitter<{ taskId: number; event: MouseEvent }>();
  @Output() editTask = new EventEmitter<TaskItem>();
  @Output() deleteTask = new EventEmitter<TaskItem>();
  @Output() changePage = new EventEmitter<number>();

  readonly priorities = Object.values(TaskPriority);
  readonly sortValues = TaskSort;
  readonly viewModes = TaskViewMode;
  readonly statuses = [
    { value: TaskStatus.Todo, label: 'To do' },
    { value: TaskStatus.InProgress, label: 'In progress' },
    { value: TaskStatus.InReview, label: 'In review' },
    { value: TaskStatus.Completed, label: 'Completed' }
  ];
  readonly columns = [
    { status: TaskStatus.Todo, label: 'To do', tone: 'todo' },
    { status: TaskStatus.InProgress, label: 'In progress', tone: 'progress' },
    { status: TaskStatus.InReview, label: 'In review', tone: 'review' },
    { status: TaskStatus.Completed, label: 'Completed', tone: 'done' }
  ];

  tasksFor(status: TaskStatus): TaskItem[] { return this.tasks.filter(task => task.status === status); }
  statusTone(status: TaskStatus): string { return ({ Todo: 'todo', InProgress: 'progress', InReview: 'review', Completed: 'done' } as const)[status]; }
  drop(event: CdkDragDrop<TaskItem[]>, status: TaskStatus): void { this.taskDrop.emit({ event, status }); }
  toggleMenu(taskId: number, event: MouseEvent): void { this.taskMenuToggle.emit({ taskId, event }); }
}
