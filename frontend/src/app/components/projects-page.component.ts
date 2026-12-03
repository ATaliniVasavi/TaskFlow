import { Component, EventEmitter, Input, Output } from '@angular/core';
import { Page, Project } from '../models/taskflow.models';

@Component({
  selector: 'tf-projects-page',
  standalone: true,
  templateUrl: './projects-page.component.html',
  styleUrl: './projects-page.component.css'
})
export class ProjectsPageComponent {
  @Input() projects: Project[] = [];
  @Input() canManage = false;
  @Input() pageData: Page<Project> | null = null;
  @Output() edit = new EventEmitter<Project>();
  @Output() openTeam = new EventEmitter<Project>();
  @Output() archive = new EventEmitter<Project>();
  @Output() pageChange = new EventEmitter<number>();
}
