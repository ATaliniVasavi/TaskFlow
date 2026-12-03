import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '../../environments/environment';
import { Page, Project, ProjectManager, ProjectManagerCandidate, ProjectMember, ProjectStatus, RemoveProjectMemberResult, Summary, TaskItem, TaskPriority, TaskSort, TaskStatus, NotificationItem } from '../models/taskflow.models';

@Injectable({ providedIn: 'root' })
export class TaskFlowApiService {
  private readonly http = inject(HttpClient);
  private readonly base = environment.apiBaseUrl;
  private options(params?: HttpParams) { return { params }; }

  projects(page = 1, pageSize = environment.pagination.projectsPageSize, search = '') { let params = new HttpParams().set('page', page).set('pageSize', pageSize); if (search) params = params.set('search', search); return this.http.get<Page<Project>>(`${this.base}/projects`, this.options(params)); }
  projectManagers() { return this.http.get<ProjectManager[]>(`${this.base}/projects/managers`, this.options()); }
  managerCandidates() { return this.http.get<ProjectManagerCandidate[]>(`${this.base}/projects/manager-candidates`, this.options()); }
  grantManagerRole(userId: number) { return this.http.post<void>(`${this.base}/projects/managers/${userId}/grant-role`, {}, this.options()); }
  createProject(request: { name: string; description?: string; deadline?: string; status?: ProjectStatus; managerId?: number }) { return this.http.post<Project>(`${this.base}/projects`, request, this.options()); }
  updateProject(id: number, request: { name: string; description?: string; deadline?: string; status: ProjectStatus; managerId?: number }) { return this.http.put<Project>(`${this.base}/projects/${id}`, request, this.options()); }
  archiveProject(id: number) { return this.http.delete<void>(`${this.base}/projects/${id}`, this.options()); }
  members(id: number) { return this.http.get<ProjectMember[]>(`${this.base}/projects/${id}/members`, this.options()); }
  addMember(id: number, email: string) { return this.http.post<ProjectMember>(`${this.base}/projects/${id}/members`, { email }, this.options()); }
  removeMember(projectId: number, userId: number, reassignTasksToUserId: number | null) {
    return this.http.post<RemoveProjectMemberResult>(`${this.base}/projects/${projectId}/members/${userId}/remove`, { reassignTasksToUserId }, this.options());
  }

  tasks(filters: { page: number; pageSize: number; projectId?: number; assigneeId?: number; status?: TaskStatus; priority?: TaskPriority; search?: string; sort?: TaskSort }) {
    let params = new HttpParams().set('page', filters.page).set('pageSize', filters.pageSize);
    for (const key of ['projectId', 'assigneeId', 'status', 'priority', 'search', 'sort'] as const) { const value = filters[key]; if (value) params = params.set(key, value); }
    return this.http.get<Page<TaskItem>>(`${this.base}/tasks`, this.options(params));
  }
  createTask(request: { title: string; projectId: number; description?: string; assigneeId?: number; priority: TaskPriority; status: TaskStatus; dueDate?: string }) { return this.http.post<TaskItem>(`${this.base}/tasks`, request, this.options()); }
  updateTask(id: number, request: { title: string; projectId: number; description?: string; assigneeId?: number; priority: TaskPriority; status: TaskStatus; dueDate?: string }) { return this.http.put<TaskItem>(`${this.base}/tasks/${id}`, request, this.options()); }
  updateStatus(id: number, status: TaskStatus) { return this.http.patch<TaskItem>(`${this.base}/tasks/${id}/status`, { status }, this.options()); }
  deleteTask(id: number) { return this.http.delete<void>(`${this.base}/tasks/${id}`, this.options()); }
  summary() { return this.http.get<Summary>(`${this.base}/dashboard/summary`, this.options()); }
  notifications() { return this.http.get<NotificationItem[]>(`${this.base}/notifications`, this.options()); }
  markRead(id: number) { return this.http.patch<void>(`${this.base}/notifications/${id}/read`, {}, this.options()); }
  markAllRead() { return this.http.patch<void>(`${this.base}/notifications/read-all`, {}, this.options()); }
}


