export enum TaskStatus { Todo = 'Todo', InProgress = 'InProgress', InReview = 'InReview', Completed = 'Completed' }
export enum TaskPriority { Low = 'Low', Medium = 'Medium', High = 'High', Urgent = 'Urgent' }
export enum ProjectStatus { Planning = 'Planning', Active = 'Active', OnHold = 'OnHold', Completed = 'Completed' }
export interface TaskItem { id: number; projectId: number; projectName: string; title: string; description?: string; assigneeId?: number; assigneeName?: string; createdById?: number | null; status: TaskStatus; priority: TaskPriority; dueDate?: string; estimatedHours?: number; createdAt: string; completedAt?: string; }
export interface Project { id: number; name: string; description?: string; managerId: number; managerName: string; deadline?: string; status: ProjectStatus; taskCount: number; completedTaskCount: number; }
export interface ProjectManager { id: number; displayName: string; email: string; }
export interface ProjectManagerCandidate extends ProjectManager { isProjectManager: boolean; }
export interface ProjectMember { userId: number; displayName: string; email: string; joinedAt: string; canBeAssigned: boolean; }
export interface RemoveProjectMemberResult { tasksReassigned: number; }
export interface Page<T> { items: T[]; page: number; pageSize: number; totalCount: number; totalPages: number; }
export interface Summary { dueToday: number; inProgress: number; completedThisWeek: number; totalTasks: number; overdue: number; }
export interface NotificationItem { id: number; type: string; payloadJson: string; createdAt: string; readAt?: string; }
export enum TaskSort { DueDate = 'dueDate', DueDateDescending = 'dueDateDesc', Title = 'title', Priority = 'priority', Newest = 'newest' }
export enum UserRole { Administrator = 'Administrator', ProjectManager = 'Project Manager', Member = 'Member', Viewer = 'Viewer' }
export enum WorkspacePage { Overview = 'overview', Tasks = 'tasks', Board = 'board', Projects = 'projects', Calendar = 'calendar', Team = 'team', Settings = 'settings' }
export enum TaskViewMode { Board = 'board', List = 'list' }

