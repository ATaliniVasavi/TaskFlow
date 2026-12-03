import { Injectable, inject } from '@angular/core';
import { Dialog } from '@angular/cdk/dialog';
import { Observable } from 'rxjs';
import { ProjectMember } from '../models/taskflow.models';
import { ReassignMemberDialogComponent, ReassignMemberDialogData, ReassignMemberDialogResult } from '../components/reassign-member-dialog.component';

@Injectable({ providedIn: 'root' })
export class ReassignMemberDialogService {
  private readonly dialog = inject(Dialog);

  open(member: ProjectMember, replacementMembers: ProjectMember[]): Observable<ReassignMemberDialogResult | undefined> {
    const data: ReassignMemberDialogData = { member, replacementMembers };
    return this.dialog.open<ReassignMemberDialogResult | undefined, ReassignMemberDialogData>(ReassignMemberDialogComponent, {
      data,
      width: '480px',
      maxWidth: 'calc(100vw - 32px)',
      panelClass: 'task-dialog-panel',
      ariaLabel: `Remove ${member.displayName} from the project`
    }).closed;
  }
}
