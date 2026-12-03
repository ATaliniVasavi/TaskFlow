import { describe, expect, it } from 'vitest';
import { TaskItem, TaskStatus } from '../models/taskflow.models';
import { TasksPageComponent } from './tasks-page.component';

describe('TasksPageComponent', () => {
  it('filters tasks by board column status', () => {
    const component = new TasksPageComponent();
    component.tasks = [
      { id: 1, status: TaskStatus.Todo } as TaskItem,
      { id: 2, status: TaskStatus.Completed } as TaskItem
    ];

    expect(component.tasksFor(TaskStatus.Todo).map(task => task.id)).toEqual([1]);
  });
});

