import { DOCUMENT, Injectable, effect, inject, signal } from '@angular/core';
import { readStorage, writeStorage } from '../storage';

export type ThemeMode = 'system' | 'light' | 'dark';

const STORAGE_KEY = 'theme';
const MODES: ThemeMode[] = ['system', 'light', 'dark'];

@Injectable({ providedIn: 'root' })
export class Theme {
  private readonly document = inject(DOCUMENT);
  readonly modes = MODES;
  readonly mode = signal<ThemeMode>(this.initial());

  constructor() {
    effect(() => {
      const mode = this.mode();
      this.document.documentElement.style.colorScheme = mode === 'system' ? '' : mode;
      writeStorage(STORAGE_KEY, mode);
    });
  }

  icon(mode: ThemeMode = this.mode()): string {
    return { system: 'brightness_auto', light: 'light_mode', dark: 'dark_mode' }[mode];
  }

  private initial(): ThemeMode {
    const stored = readStorage(STORAGE_KEY);
    return MODES.includes(stored as ThemeMode) ? (stored as ThemeMode) : 'system';
  }
}
