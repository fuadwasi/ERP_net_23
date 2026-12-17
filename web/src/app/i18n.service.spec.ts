import { TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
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

  it('loads remote resources from the API and persists preference for signed-in users', async () => {
    localStorage.setItem('erp.token', 'test-token');
    localStorage.setItem('erp.tenantId', '11111111-1111-1111-1111-111111111111');
    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce({
        ok: true,
        json: async () => [
          { resourceKey: 'custom.remote', text: 'দূরবর্তী মান', status: 'Published', version: 1 },
          { resourceKey: 'custom.draft', text: 'Draft', status: 'Draft', version: 1 },
        ],
      })
      .mockResolvedValue({ ok: true, json: async () => [] });
    vi.stubGlobal('fetch', fetchMock);
    const service = TestBed.inject(I18nService);
    await service.loadRemoteResources();
    expect(service.t('custom.remote')).toBe('দূরবর্তী মান');
    expect(service.t('custom.draft')).toBe('custom.draft');
    service.setLocale('bn-BD');
    expect(localStorage.getItem('erp.locale')).toBe('bn-BD');
    await Promise.resolve();
    await Promise.resolve();
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/app/users/me/preferences',
      expect.objectContaining({ method: 'PUT', body: JSON.stringify({ language: 'bn-BD' }) }),
    );
    vi.unstubAllGlobals();
  });

  it('applies user preference only when no locale is already saved', () => {
    const service = TestBed.inject(I18nService);
    service.applyUserPreference('bn-BD');
    expect(service.locale()).toBe('bn-BD');
    service.setLocale('en');
    service.applyUserPreference('bn-BD');
    expect(service.locale()).toBe('en');
  });
});
