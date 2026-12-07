import { TestBed } from '@angular/core/testing';
import { I18n } from './i18n';
import { en } from './en';
import { uk } from './uk';

describe('I18n', () => {
  beforeEach(() => localStorage.clear());

  it('defaults to Ukrainian and toggles to English', () => {
    const i18n = TestBed.inject(I18n);
    expect(i18n.t('login.submit')).toBe('Увійти');

    i18n.toggle();
    expect(i18n.t('login.submit')).toBe('Sign in');
  });

  it('interpolates params', () => {
    const i18n = TestBed.inject(I18n);
    expect(i18n.t('home.greeting', { name: 'Олена' })).toBe('Вітаємо, Олена');
  });

  it('returns unknown keys as is', () => {
    expect(TestBed.inject(I18n).t('missing.key')).toBe('missing.key');
  });

  it('has the same keys in every language', () => {
    expect(Object.keys(uk).sort()).toEqual(Object.keys(en).sort());
  });
});
