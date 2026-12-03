import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../services/auth.service';
import { ThemeService } from '../services/theme.service';
import { ToastService } from '../services/toast.service';

type ResetStep = 'email' | 'otp' | 'password' | null;

@Component({
  selector: 'tf-auth',
  standalone: true,
  imports: [FormsModule],
  templateUrl: './auth.component.html',
  styleUrl: './auth.component.css'
})
export class AuthComponent {
  private readonly auth = inject(AuthService);
  private readonly toastService = inject(ToastService);
  readonly theme = inject(ThemeService);
  readonly isRegister = signal(false);
  readonly busy = signal(false);
  readonly resetStep = signal<ResetStep>(null);
  displayName = '';
  email = '';
  password = '';
  otp = '';
  newPassword = '';
  confirmPassword = '';

  get heading(): string {
    if (this.resetStep() === 'email') return 'Reset your password';
    if (this.resetStep() === 'otp') return 'Check your code';
    if (this.resetStep() === 'password') return 'Choose a new password';
    return this.isRegister() ? 'Create your account' : 'Welcome back';
  }

  get subtitle(): string {
    if (this.resetStep() === 'email') return 'Enter the email address on your account.';
    if (this.resetStep() === 'otp') return 'We generated a six-digit verification code.';
    if (this.resetStep() === 'password') return 'Set a new password for your account.';
    return this.isRegister() ? 'Start organizing projects with your team.' : 'Sign in to continue to your workspace.';
  }

  setMode(register: boolean): void { this.isRegister.set(register); }
  setResetStep(step: ResetStep): void { this.resetStep.set(step); }
  startReset(): void { this.otp = ''; this.newPassword = ''; this.confirmPassword = ''; this.setResetStep('email'); }
  leaveReset(): void { this.setResetStep(null); }

  submit(): void {
    this.busy.set(true);
    const request = this.isRegister()
      ? this.auth.register(this.displayName.trim(), this.email.trim(), this.password)
      : this.auth.login(this.email.trim(), this.password);
    request.subscribe({ error: error => { this.toastService.error(AuthService.errorMessage(error)); this.busy.set(false); }, next: () => this.busy.set(false) });
  }

  requestReset(): void {
    this.busy.set(true);
    this.auth.requestPasswordReset(this.email.trim()).subscribe({
      error: error => { this.toastService.error(AuthService.errorMessage(error)); this.busy.set(false); },
      next: response => {
        this.busy.set(false); this.setResetStep('otp');
        this.toastService.info(response.developmentOtp ? `Development reset code: ${response.developmentOtp}` : response.message);
      }
    });
  }

  verifyOtp(): void {
    this.busy.set(true);
    this.auth.verifyPasswordResetOtp(this.email.trim(), this.otp.trim()).subscribe({
      error: error => { this.toastService.error(AuthService.errorMessage(error)); this.busy.set(false); },
      next: () => { this.busy.set(false); this.setResetStep('password'); }
    });
  }

  completeReset(): void {
    if (this.newPassword !== this.confirmPassword) { this.toastService.warning('The passwords do not match.'); return; }
    this.busy.set(true);
    this.auth.resetPassword(this.email.trim(), this.otp.trim(), this.newPassword).subscribe({
      error: error => { this.toastService.error(AuthService.errorMessage(error)); this.busy.set(false); },
      next: () => {
        this.busy.set(false); this.setResetStep(null); this.isRegister.set(false);
        this.password = ''; this.otp = ''; this.newPassword = ''; this.confirmPassword = '';
        this.toastService.success('Password updated. Sign in with your new password.');
      }
    });
  }

}


