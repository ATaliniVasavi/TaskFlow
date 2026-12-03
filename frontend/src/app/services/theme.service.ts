import { Injectable, effect, signal } from '@angular/core';

export type Theme = 'light' | 'dark';

@Injectable({ providedIn: 'root' })
export class ThemeService {
  readonly theme = signal<Theme>(this.readTheme());

  constructor() {
    effect(() => {
      const selected = this.theme();
      document.documentElement.dataset['theme'] = selected;
      localStorage.setItem('taskflow.theme', selected);
    });
  }

  toggle(): void {
    this.theme.update(current => current === 'light' ? 'dark' : 'light');
  }

  private readTheme(): Theme {
    return localStorage.getItem('taskflow.theme') === 'dark' ? 'dark' : 'light';
  }
}

