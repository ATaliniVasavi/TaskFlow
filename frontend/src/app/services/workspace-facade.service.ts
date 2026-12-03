import { Injectable, inject, signal } from '@angular/core';
import { catchError, forkJoin, of } from 'rxjs';
import { environment } from '../../environments/environment';
import { NotificationItem, Page, Project, ProjectManager, ProjectManagerCandidate, ProjectMember, Summary, TaskItem, TaskPriority, TaskSort, TaskStatus } from '../models/taskflow.models';
import { TaskFlowApiService } from './taskflow-api.service';
import { ToastService } from './toast.service';
import { AuthService } from './auth.service';

export interface WorkspaceTaskFilters {
  projectId?: number;
  assigneeId?: number;
  status?: TaskStatus;
  priority?: TaskPriority;
  search?: string;
  sort: TaskSort;
  page: number;
}

@Injectable({ providedIn: 'root' })
export class WorkspaceFacade {
  private readonly api = inject(TaskFlowApiService);
  private readonly toast = inject(ToastService);

  readonly projects = signal<Project[]>([]);
  readonly projectPageData = signal<Page<Project> | null>(null);
  readonly tasks = signal<TaskItem[]>([]);
  readonly pageData = signal<Page<TaskItem> | null>(null);
  readonly summary = signal<Summary | null>(null);
  readonly notifications = signal<NotificationItem[]>([]);
  readonly members = signal<ProjectMember[]>([]);
  readonly filterAssignees = signal<ProjectMember[]>([]);
  readonly projectManagers = signal<ProjectManager[]>([]);
  readonly managerCandidates = signal<ProjectManagerCandidate[]>([]);
  readonly loading = signal(false);

  loadWorkspace(isAdmin: boolean, filters: WorkspaceTaskFilters): void {
    this.loading.set(true);
    this.api.projects(1, environment.pagination.projectsPageSize).subscribe({
      next: projectsPage => {
        this.projects.set(projectsPage.items);
        this.projectPageData.set(projectsPage);
        this.loadAllFilterAssignees(projectsPage.items);
        this.refreshTasks(filters);
        this.api.summary().subscribe({ next: result => this.summary.set(result), error: error => this.showError(error) });
        this.api.notifications().subscribe({ next: result => this.notifications.set(result), error: error => this.showError(error) });
        if (isAdmin) {
          this.api.projectManagers().subscribe({ next: result => this.projectManagers.set(result), error: error => this.showError(error) });
          this.api.managerCandidates().subscribe({ next: result => this.managerCandidates.set(result), error: error => this.showError(error) });
        }
      },
      error: error => { this.showError(error); this.loading.set(false); }
    });
  }

  refreshTasks(filters: WorkspaceTaskFilters, correctPage?: (page: number) => void): void {
    this.api.tasks({
      page: filters.page,
      pageSize: environment.pagination.tasksPageSize,
      projectId: filters.projectId,
      assigneeId: filters.assigneeId,
      status: filters.status,
      priority: filters.priority,
      search: filters.search,
      sort: filters.sort
    }).subscribe({
      next: result => {
        if (result.totalPages > 0 && filters.page > result.totalPages) {
          correctPage?.(result.totalPages);
          this.refreshTasks({ ...filters, page: result.totalPages }, correctPage);
          return;
        }
        if (result.totalPages === 0 && filters.page !== 1) {
          correctPage?.(1);
          this.refreshTasks({ ...filters, page: 1 }, correctPage);
          return;
        }
        this.pageData.set(result);
        this.tasks.set(result.items);
        this.loading.set(false);
      },
      error: error => { this.showError(error); this.loading.set(false); }
    });
  }

  changeProjectPage(page: number): void {
    this.api.projects(page, environment.pagination.projectsPageSize).subscribe({
      next: result => {
        this.projectPageData.set(result);
        this.projects.update(existing => [...new Map([...existing, ...result.items].map(project => [project.id, project])).values()]);
        this.loadAllFilterAssignees(this.projects());
      },
      error: error => this.showError(error)
    });
  }

  loadProjectAssignees(projectId: number): void {
    this.api.members(projectId).subscribe({
      next: result => this.filterAssignees.set(result),
      error: error => { this.filterAssignees.set([]); this.showError(error); }
    });
  }

  loadAllProjectAssignees(): void { this.loadAllFilterAssignees(this.projects()); }

  loadMembers(projectId: number | ''): void {
    if (!projectId) { this.members.set([]); return; }
    this.api.members(projectId).subscribe({
      next: result => this.members.set(result),
      error: error => this.showError(error)
    });
  }

  reset(): void {
    this.projects.set([]);
    this.projectPageData.set(null);
    this.tasks.set([]);
    this.pageData.set(null);
    this.summary.set(null);
    this.notifications.set([]);
    this.members.set([]);
    this.filterAssignees.set([]);
    this.projectManagers.set([]);
    this.managerCandidates.set([]);
    this.loading.set(false);
  }

  private loadAllFilterAssignees(projects: Project[]): void {
    if (!projects.length) { this.filterAssignees.set([]); return; }
    forkJoin(projects.map(project => this.api.members(project.id))).pipe(
      catchError(error => {
        this.filterAssignees.set([]);
        this.showError(error);
        return of([] as ProjectMember[][]);
      })
    ).subscribe(groups => {
      const unique = new Map<number, ProjectMember>();
      for (const member of groups.flat()) if (member.canBeAssigned) unique.set(member.userId, member);
      this.filterAssignees.set([...unique.values()].sort((first, second) => first.displayName.localeCompare(second.displayName)));
    });
  }

  private showError(error: unknown): void {
    this.toast.error(AuthService.errorMessage(error));
  }
}
