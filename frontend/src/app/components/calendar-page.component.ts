import { Component, EventEmitter, Input, Output } from '@angular/core';
import { Page, TaskItem, TaskStatus } from '../models/taskflow.models';

@Component({
  selector: 'tf-calendar-page',
  standalone: true,
  templateUrl: './calendar-page.component.html',
  styleUrl: './calendar-page.component.css'
})
export class CalendarPageComponent {
  @Input() tasks: TaskItem[] = [];
  @Input() pageData: Page<TaskItem> | null = null;
  @Input() page = 1;
  @Input() canEditTask: (task: TaskItem) => boolean = () => false;
  @Output() editTask = new EventEmitter<TaskItem>();
  @Output() changePage = new EventEmitter<number>();

  get sortedTasks(): TaskItem[] {
    return [...this.tasks].sort((first, second) => (first.dueDate || '9999').localeCompare(second.dueDate || '9999'));
  }

  statusTone(status: TaskStatus): string {
    return ({ Todo: 'todo', InProgress: 'progress', InReview: 'review', Completed: 'done' } as const)[status];
  }
}
