import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ProjectMember } from '../models/taskflow.models';

export interface ReassignMemberDialogData {
  member: ProjectMember;
  replacementMembers: ProjectMember[];
}

export interface ReassignMemberDialogResult {
  replacementAssigneeId: number | null;
}

@Component({
  standalone: true,
  imports: [FormsModule],
  templateUrl: './reassign-member-dialog.component.html',
  styleUrl: './reassign-member-dialog.component.css'
})
export class ReassignMemberDialogComponent {
  readonly data = inject<ReassignMemberDialogData>(DIALOG_DATA);
  readonly ref = inject<DialogRef<ReassignMemberDialogResult | undefined>>(DialogRef);
  replacementAssigneeId: number | null = null;

  submit(): void {
    this.ref.close({ replacementAssigneeId: this.replacementAssigneeId });
  }
}
