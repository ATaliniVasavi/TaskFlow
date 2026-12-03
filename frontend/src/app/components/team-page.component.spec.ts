import { describe, expect, it } from 'vitest';
import { Project, ProjectMember } from '../models/taskflow.models';
import { TeamPageComponent } from './team-page.component';

describe('TeamPageComponent', () => {
  it('protects the project manager from removal', () => {
    const component = new TeamPageComponent();
    component.selectedProjectId = 10;
    component.projects = [{ id: 10, managerId: 20 } as Project];
    const projectManager = { userId: 20 } as ProjectMember;

    expect(component.isProjectManagerMember(projectManager)).toBe(true);
  });
});

