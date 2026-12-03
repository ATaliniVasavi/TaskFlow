import { describe, expect, it } from 'vitest';
import { TaskItem, TaskStatus } from '../models/taskflow.models';
import { CalendarPageComponent } from './calendar-page.component';

describe('CalendarPageComponent', () => {
  it('sorts tasks with dated tasks before tasks without a due date', () => {
    const component = new CalendarPageComponent();
    component.tasks = [
      { id: 1, dueDate: undefined } as TaskItem,
      { id: 2, dueDate: '2026-12-02', status: TaskStatus.Todo } as TaskItem
    ];

    expect(component.sortedTasks.map(task => task.id)).toEqual([2, 1]);
  });
});

