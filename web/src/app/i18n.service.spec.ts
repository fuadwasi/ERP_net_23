import { TestBed } from '@angular/core/testing';
import { I18nService, translations } from './i18n.service';

describe('I18nService', () => {
  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({});
  });

  it('defaults to English and contains both bn-BD and en keys', () => {
    const service = TestBed.inject(I18nService);
    expect(service.locale()).toBe('en');
    expect(service.t('auth.signIn')).toBe('Sign in');
    for (const [key, value] of Object.entries(translations)) {
      expect(value['bn-BD'], `${key} bn-BD`).toBeTruthy();
      expect(value.en, `${key} en`).toBeTruthy();
    }
  });

  it('switches to Bangla and persists the preference', () => {
    const service = TestBed.inject(I18nService);
    service.setLocale('bn-BD');
    expect(service.locale()).toBe('bn-BD');
    expect(service.t('auth.signIn')).toBe('সাইন ইন');
    expect(localStorage.getItem('erp.locale')).toBe('bn-BD');
    service.toggle();
    expect(service.locale()).toBe('en');
  });
});
