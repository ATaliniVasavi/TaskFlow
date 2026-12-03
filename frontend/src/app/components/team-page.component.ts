import { Component, EventEmitter, Input, Output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Project, ProjectManagerCandidate, ProjectMember } from '../models/taskflow.models';

@Component({
  selector: 'tf-team-page',
  standalone: true,
  imports: [FormsModule],
  templateUrl: './team-page.component.html',
  styleUrl: './team-page.component.css'
})
export class TeamPageComponent {
  @Input() isAdmin = false;
  @Input() canManage = false;
  @Input() projects: Project[] = [];
  @Input() candidates: ProjectManagerCandidate[] = [];
  @Input() members: ProjectMember[] = [];
  @Input() selectedProjectId: number | '' = '';
  @Output() selectedProjectIdChange = new EventEmitter<number | ''>();
  @Output() addMember = new EventEmitter<{ projectId: number; email: string }>();
  @Output() removeMember = new EventEmitter<{ projectId: number; member: ProjectMember }>();
  @Output() grantManager = new EventEmitter<ProjectManagerCandidate>();

  memberEmail = '';

  initials(name: string): string {
    return name.split(/\s+/).slice(0, 2).map(part => part[0] || '').join('').toUpperCase();
  }

  isProjectManagerMember(member: ProjectMember): boolean {
    return this.projects.find(project => project.id === this.selectedProjectId)?.managerId === member.userId;
  }

  submitMember(): void {
    if (!this.selectedProjectId || !this.memberEmail.trim()) return;
    this.addMember.emit({ projectId: this.selectedProjectId, email: this.memberEmail.trim() });
    this.memberEmail = '';
  }

  remove(member: ProjectMember): void {
    if (typeof this.selectedProjectId === 'number') {
      this.removeMember.emit({ projectId: this.selectedProjectId, member });
    }
  }
}
