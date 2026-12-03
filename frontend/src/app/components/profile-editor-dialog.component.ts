import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';

export interface ProfileEditorData { displayName: string; email: string; }
export interface ProfileEditorValue { displayName: string; currentPassword?: string; newPassword?: string; }

@Component({
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './profile-editor-dialog.component.html',
  styleUrl: './profile-editor-dialog.component.css'
})
export class ProfileEditorDialogComponent {
  readonly data = inject<ProfileEditorData>(DIALOG_DATA);
  readonly ref = inject<DialogRef<ProfileEditorValue | undefined>>(DialogRef);
  private readonly fb = inject(FormBuilder);
  readonly changePassword = signal(false);
  readonly error = signal('');
  readonly form = this.fb.nonNullable.group({
    displayName: [this.data.displayName, [Validators.required, Validators.minLength(2), Validators.maxLength(160)]],
    currentPassword: [''], newPassword: [''], confirmPassword: ['']
  });

  submit(): void {
    this.error.set('');
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    const values = this.form.getRawValue();
    if (this.changePassword()) {
      if (!values.currentPassword) { this.error.set('Enter your current password.'); return; }
      if (values.newPassword.length < 8 || !/[A-Z]/.test(values.newPassword) || !/[a-z]/.test(values.newPassword) || !/\d/.test(values.newPassword)) {
        this.error.set('New password must be at least 8 characters and include uppercase, lowercase, and a number.'); return;
      }
      if (values.newPassword !== values.confirmPassword) { this.error.set('The password confirmation does not match.'); return; }
    }
    this.ref.close({ displayName: values.displayName.trim(),
      currentPassword: this.changePassword() ? values.currentPassword : undefined,
      newPassword: this.changePassword() ? values.newPassword : undefined });
  }
}


