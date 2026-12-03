import { Component, computed, effect, HostListener, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DatePipe } from '@angular/common';
import { CdkDragDrop } from '@angular/cdk/drag-drop';
import { AuthComponent } from './auth.component';
import { AuthService } from '../services/auth.service';
import { ThemeService } from '../services/theme.service';
import { TaskDialogService } from '../services/task-dialog.service';
import { RealtimeService } from '../services/realtime.service';
import { NotificationItem, Project, ProjectManager, ProjectManagerCandidate, ProjectMember, TaskItem, TaskPriority, TaskSort, TaskStatus, TaskViewMode, UserRole, WorkspacePage } from '../models/taskflow.models';
import { TaskFlowApiService } from '../services/taskflow-api.service';
import { ProjectDialogService } from '../services/project-dialog.service';
import { ProfileDialogService } from '../services/profile-dialog.service';
import { ConfirmDialogService } from '../services/confirm-dialog.service';
import { ProjectsPageComponent } from './projects-page.component';
import { TeamPageComponent } from './team-page.component';
import { CalendarPageComponent } from './calendar-page.component';
import { TasksPageComponent } from './tasks-page.component';
import { OverviewPageComponent } from './overview-page.component';
import { ToastContainerComponent } from './toast-container.component';
import { ToastService } from '../services/toast.service';
import { ReassignMemberDialogService } from '../services/reassign-member-dialog.service';
import { WorkspaceFacade } from '../services/workspace-facade.service';

@Component({
  selector: 'tf-root', standalone: true, imports: [FormsModule, DatePipe, AuthComponent, ProjectsPageComponent, TeamPageComponent, CalendarPageComponent, TasksPageComponent, OverviewPageComponent, ToastContainerComponent],
  templateUrl: './app.component.html',
  styleUrl: './app.component.css'
})
export class AppComponent {
  readonly WorkspacePage = WorkspacePage;
  readonly TaskViewMode = TaskViewMode;
  readonly auth = inject(AuthService); readonly theme = inject(ThemeService); private readonly workspace = inject(WorkspaceFacade); private readonly api = inject(TaskFlowApiService); private readonly taskDialogs = inject(TaskDialogService); private readonly projectDialogs = inject(ProjectDialogService); private readonly profileDialogs = inject(ProfileDialogService); private readonly confirmDialogs = inject(ConfirmDialogService); private readonly reassignMemberDialogs = inject(ReassignMemberDialogService); private readonly realtime = inject(RealtimeService); private readonly toast = inject(ToastService);
  readonly view = signal<WorkspacePage>(WorkspacePage.Board);
  readonly viewMode = signal<TaskViewMode>(TaskViewMode.Board);
  readonly projects = this.workspace.projects; readonly tasks = this.workspace.tasks;
  readonly projectPageData = this.workspace.projectPageData; readonly pageData = this.workspace.pageData;
  readonly summary = this.workspace.summary; readonly notifications = this.workspace.notifications;
  readonly members = this.workspace.members; readonly filterAssignees = this.workspace.filterAssignees;
  readonly projectManagers = this.workspace.projectManagers; readonly managerCandidates = this.workspace.managerCandidates;
  readonly teamProjectId = signal<number | ''>('');
  readonly selectedProjectId = signal<number | ''>(''); readonly assigneeFilter = signal<number | ''>(''); readonly statusFilter = signal<TaskStatus | ''>(''); readonly priorityFilter = signal<TaskPriority | ''>(''); readonly sort = signal<TaskSort>(TaskSort.DueDate);
  readonly search = signal(''); readonly page = signal(1); readonly loading = this.workspace.loading; readonly notificationsOpen = signal(false);
  readonly openTaskMenuId = signal<number | null>(null);
  readonly canEditTaskOnPage = (task: TaskItem) => this.canManageTask(task);
  readonly canManageTaskOnPage = (task: TaskItem) => this.canManageTask(task);
  readonly canDeleteTaskOnPage = (task: TaskItem) => this.canDeleteTask(task);
  readonly todayLabel = new Intl.DateTimeFormat('en-US',{weekday:'long',month:'long',day:'numeric',year:'numeric'}).format(new Date()).toUpperCase();
  readonly unreadCount = computed(() => this.notifications().filter(x => !x.readAt).length);
  get initials(): string { return this.initialsFor(this.auth.currentUser()?.displayName ?? 'Task Flow'); }
  get canManage(): boolean { return this.auth.currentUser()?.roles.some(role => [UserRole.Administrator, UserRole.ProjectManager].includes(role as UserRole)) ?? false; }
  get isAdmin(): boolean { return this.auth.currentUser()?.roles.includes(UserRole.Administrator) ?? false; }
  get canWrite(): boolean { return this.canManage || (this.auth.currentUser()?.roles.includes(UserRole.Member) ?? false); }
  get taskCreationProjects():Project[]{const user=this.auth.currentUser();if(!user)return[];return this.projects().filter(project=>user.roles.includes(UserRole.Administrator)||(user.roles.includes(UserRole.ProjectManager)&&project.managerId===user.userId)||user.roles.includes(UserRole.Member));}
  get canCreateTask():boolean{return this.taskCreationProjects.length>0&&this.canWrite;}
  get manageableProjectIds():number[]{const user=this.auth.currentUser();if(!user)return[];return user.roles.includes('Administrator')?this.projects().map(project=>project.id):this.projects().filter(project=>user.roles.includes('Project Manager')&&project.managerId===user.userId).map(project=>project.id);}
  private lastUserId: number | null | undefined;
  constructor() {
    this.realtime.notifications.subscribe(notification => this.notifications.update(items => [notification, ...items.filter(item => item.id !== notification.id)].slice(0, 50)));
    this.realtime.taskChanges.subscribe(() => { if (this.auth.currentUser()) this.loadWorkspace(); });
    effect(() => {
      const user = this.auth.currentUser();
      const userId = user?.userId ?? null;
      if (userId === this.lastUserId) return;
      this.lastUserId = userId;
      if (user) {
        this.realtime.connect(); this.selectedProjectId.set(''); this.assigneeFilter.set(''); this.statusFilter.set(''); this.priorityFilter.set(''); this.search.set(''); this.page.set(1); this.loadWorkspace();
      } else {
        this.realtime.disconnect(); this.workspace.reset();
      }
    });
  }
  get pageTitle(): string { return ({
    [WorkspacePage.Overview]: 'Overview', [WorkspacePage.Tasks]: 'My tasks', [WorkspacePage.Board]: 'My tasks',
    [WorkspacePage.Projects]: 'Projects', [WorkspacePage.Calendar]: 'Calendar', [WorkspacePage.Team]: 'Team', [WorkspacePage.Settings]: 'Settings'
  } as const)[this.view()]; }
  private loadWorkspace(): void {
    this.workspace.loadWorkspace(this.isAdmin, this.taskFilters());
  }
  refreshTasks(): void {
    this.workspace.refreshTasks(this.taskFilters(), correctedPage => this.page.set(correctedPage));
  }
  private taskFilters() { return { page: this.page(), projectId: this.selectedProjectId() || undefined, assigneeId: this.assigneeFilter() || undefined, status: this.statusFilter() || undefined, priority: this.priorityFilter() || undefined, search: this.search().trim() || undefined, sort: this.sort() }; }
  setView(value: WorkspacePage): void { this.view.set(value); if(value===WorkspacePage.Team&&this.teamProjectId()) this.loadMembers(this.teamProjectId()); }
  changeProjectPage(page: number): void { this.workspace.changeProjectPage(page); }
  chooseProject(id: number): void { this.setView(WorkspacePage.Board); this.applyProjectFilter(id); }
  changePage(delta:number): void { this.page.set(Math.max(1, this.page()+delta)); this.refreshTasks(); }
  applyProjectFilter(id:number | ''):void{this.selectedProjectId.set(id);this.assigneeFilter.set('');this.page.set(1);if(id)this.loadFilterAssignees(id);else this.workspace.loadAllProjectAssignees();this.refreshTasks();}
  resetAndRefresh():void{this.page.set(1);this.refreshTasks();}
  changeAssigneeFilter(value:number | ''):void{this.assigneeFilter.set(value);this.resetAndRefresh();}
  changeStatusFilter(value:TaskStatus | ''):void{this.statusFilter.set(value);this.resetAndRefresh();}
  changePriorityFilter(value:TaskPriority | ''):void{this.priorityFilter.set(value);this.resetAndRefresh();}
  changeSort(value:TaskSort):void{this.sort.set(value);this.resetAndRefresh();}
  setSearch(value:string):void{this.search.set(value);this.page.set(1);this.refreshTasks();}
  initialsFor(name:string):string{return name.split(/\s+/).slice(0,2).map(x=>x[0]||'').join('').toUpperCase();}
  openTaskForm():void{this.taskDialogs.open({projects:this.taskCreationProjects,canManage:this.canManage,manageableProjectIds:this.manageableProjectIds,selectedProjectId:this.selectedProjectId()}).subscribe(value=>{if(!value)return;this.api.createTask(value).subscribe({next:()=>{this.toast.success('Task created successfully.');this.reload();},error:e=>this.fail(e)});});}
  canManageTask(task:TaskItem):boolean{const user=this.auth.currentUser();return !!user&&(user.roles.includes(UserRole.Administrator)||(user.roles.includes(UserRole.ProjectManager)&&this.projects().some(project=>project.id===task.projectId&&project.managerId===user.userId)));}
  toggleTaskMenu(taskId:number,event:MouseEvent):void{event.stopPropagation();this.openTaskMenuId.update(current=>current===taskId?null:taskId);}
  editTask(task:TaskItem):void{this.openTaskMenuId.set(null);if(!this.canManageTask(task))return;const editableProjects=this.isAdmin?this.projects():this.projects().filter(project=>project.managerId===this.auth.currentUser()?.userId);this.taskDialogs.open({projects:editableProjects,canManage:true,manageableProjectIds:this.manageableProjectIds,task,selectedProjectId:task.projectId}).subscribe(value=>{if(!value)return;this.api.updateTask(task.id,value).subscribe({next:()=>{this.toast.success('Task updated successfully.');this.reload();},error:e=>this.fail(e)});});}
  canDeleteTask(task:TaskItem):boolean{return this.canManageTask(task) || (this.auth.currentUser()?.roles.includes(UserRole.Member) === true && task.createdById === this.auth.currentUser()?.userId);}
  deleteTask(task:TaskItem):void{this.openTaskMenuId.set(null);if(!this.canDeleteTask(task))return;this.confirmDialogs.open({title:'Delete task?',message:`“${task.title}” will be permanently deleted. This action cannot be undone.`}).subscribe(confirmed=>{if(confirmed)this.api.deleteTask(task.id).subscribe({next:()=>{this.toast.success('Task deleted successfully.');this.reload();},error:e=>this.fail(e)});});}
  drop(event:CdkDragDrop<TaskItem[]>,status:TaskStatus):void{const moved=event.previousContainer.data[event.previousIndex];if(!moved||moved.status===status)return;const old=moved.status;moved.status=status;this.api.updateStatus(moved.id,status).subscribe({next:()=>{this.toast.info('Task status updated.');this.reload();},error:e=>{moved.status=old;this.fail(e);}});}
  openProjectForm():void{this.openProjectEditor();}
  openProfileSettings():void{
    const user=this.auth.currentUser();if(!user)return;
    this.profileDialogs.open({displayName:user.displayName,email:user.email}).subscribe(value=>{
      if(!value)return;
      this.auth.updateProfile(value).subscribe({next:()=>this.toast.success('Profile updated successfully.'),error:error=>this.fail(error)});
    });
  }
  editProject(project:Project):void{if(this.canManage)this.openProjectEditor(project);}
  private openProjectEditor(project?:Project):void{
    const open=(managers:ProjectManager[])=>this.projectDialogs.open({isAdmin:this.isAdmin,managers,project}).subscribe(value=>{
      if(!value)return;
      const call=project?this.api.updateProject(project.id,value):this.api.createProject(value);
      call.subscribe({next:()=>{this.toast.success(project?'Project updated successfully.':'Project created successfully.');this.loadWorkspace();},error:error=>this.fail(error)});
    });
    if(this.isAdmin&&!this.projectManagers().length){
      this.api.projectManagers().subscribe({next:managers=>{this.projectManagers.set(managers);open(managers);},error:error=>this.fail(error)});
      return;
    }
    open(this.projectManagers());
  }
  archiveProject(project:Project):void{this.confirmDialogs.open({title:'Archive project?',message:`“${project.name}” will be archived.`,confirmLabel:'Archive'}).subscribe(confirmed=>{if(confirmed)this.api.archiveProject(project.id).subscribe({next:()=>{this.toast.info('Project archived.');this.loadWorkspace();},error:e=>this.fail(e)});});}
  selectTeamProject(project:Project):void{this.setView(WorkspacePage.Team);this.loadMembers(project.id);}
  loadFilterAssignees(projectId:number):void{this.workspace.loadProjectAssignees(projectId);}
  loadMembers(projectId:number | ''):void{this.teamProjectId.set(projectId);this.workspace.loadMembers(projectId);}
  grantManagerRole(candidate:ProjectManagerCandidate):void{this.api.grantManagerRole(candidate.id).subscribe({next:()=>{this.toast.success(`Manager access granted to ${candidate.displayName}.`);this.api.managerCandidates().subscribe({next:x=>this.managerCandidates.set(x),error:e=>this.fail(e)});this.api.projectManagers().subscribe({next:x=>this.projectManagers.set(x),error:e=>this.fail(e)});},error:e=>this.fail(e)});}
  addTeamMember(request:{projectId:number;email:string}):void{this.api.addMember(request.projectId,request.email).subscribe({next:()=>{this.toast.success('Person added to the project.');this.loadMembers(request.projectId);},error:e=>this.fail(e)});}
  removeTeamMember(request:{projectId:number;member:ProjectMember}):void{
    const otherMembers = this.members().filter(member => member.userId !== request.member.userId && member.canBeAssigned);
    this.reassignMemberDialogs.open(request.member, otherMembers).subscribe(result => {
      if (!result) return;
      this.api.removeMember(request.projectId, request.member.userId, result.replacementAssigneeId).subscribe({
        next: response => {
          const assignmentNote = response.tasksReassigned
            ? `${response.tasksReassigned} task(s) ${result.replacementAssigneeId ? 'reassigned' : 'left unassigned'}.`
            : 'No tasks needed reassignment.';
          this.toast.success(`${request.member.displayName} removed. ${assignmentNote}`);
          this.loadMembers(request.projectId);
        },
        error: error => this.fail(error)
      });
    });
  }
  toggleNotifications():void{this.notificationsOpen.update(x=>!x);if(this.notificationsOpen())this.api.notifications().subscribe({next:x=>this.notifications.set(x),error:e=>this.fail(e)});}
  closeNotifications():void{this.notificationsOpen.set(false);}
  @HostListener('document:click', ['$event'])
  closeNotificationsOnOutsideClick(event:MouseEvent):void{const target=event.target;if(!(target instanceof Element))return;if(this.notificationsOpen()&&!target.closest('.notification-trigger'))this.closeNotifications();if(this.openTaskMenuId()!==null&&!target.closest('.task-menu-container'))this.openTaskMenuId.set(null);}
  notificationTitle(note:NotificationItem):string{try{const p=JSON.parse(note.payloadJson);return `${note.type==='task.assigned'?'Task assigned':'Task update'}: ${p.title||'Open your tasks'}`;}catch{return 'TaskFlow update';}}
  markRead(note:NotificationItem):void{if(note.readAt)return;this.api.markRead(note.id).subscribe({next:()=>this.notifications.update(all=>all.map(x=>x.id===note.id?{...x,readAt:new Date().toISOString()}:x)),error:e=>this.fail(e)});}
  markAllRead():void{this.api.markAllRead().subscribe({next:()=>this.notifications.update(all=>all.map(x=>({...x,readAt:x.readAt||new Date().toISOString()}))),error:e=>this.fail(e)});}
  private reload():void{this.loadWorkspace();}
  private fail(error:unknown):void{this.toast.error(AuthService.errorMessage(error));}
}



