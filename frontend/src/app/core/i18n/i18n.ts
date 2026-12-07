import { DOCUMENT, Injectable, Pipe, PipeTransform, effect, inject, signal } from '@angular/core';
import { TranslationKey, en } from './en';
import { uk } from './uk';
import { readStorage, writeStorage } from '../storage';

export type Lang = 'uk' | 'en';
export type TranslationParams = Record<string, string | number>;
export type Key = TranslationKey | (string & {});

const dictionaries: Record<Lang, Record<TranslationKey, string>> = { uk, en };
const STORAGE_KEY = 'lang';

@Injectable({ providedIn: 'root' })
export class I18n {
  private readonly document = inject(DOCUMENT);
  readonly lang = signal<Lang>(readStorage(STORAGE_KEY) === 'en' ? 'en' : 'uk');

  constructor() {
    effect(() => {
      const lang = this.lang();
      this.document.documentElement.lang = lang;
      writeStorage(STORAGE_KEY, lang);
    });
  }

  toggle(): void {
    this.lang.update((lang) => (lang === 'uk' ? 'en' : 'uk'));
  }

  t(key: Key, params?: TranslationParams): string {
    const text = this.has(key) ? dictionaries[this.lang()][key] : key;
    if (!params) return text;
    return text.replace(/\{(\w+)\}/g, (match, name: string) =>
      name in params ? String(params[name]) : match,
    );
  }

  has(key: string): key is TranslationKey {
    return key in en;
  }
}

@Pipe({ name: 't', pure: false })
export class TranslatePipe implements PipeTransform {
  private readonly i18n = inject(I18n);

  transform(key: Key, params?: TranslationParams): string {
    return this.i18n.t(key, params);
  }
}
