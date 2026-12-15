import { Injectable, signal } from '@angular/core';

export type Locale = 'bn-BD' | 'en';

export const translations: Record<string, Record<Locale, string>> = {
  'app.title': { 'bn-BD': 'ইআরপি কোর প্ল্যাটফর্ম', en: 'ERP Core Platform' },
  'app.subtitle': {
    'bn-BD': 'বাংলাদেশ-কেন্দ্রিক মাল্টি-টেন্যান্ট প্ল্যাটফর্ম',
    en: 'Bangladesh-focused multi-tenant platform',
  },
  'auth.signIn': { 'bn-BD': 'সাইন ইন', en: 'Sign in' },
  'auth.signOut': { 'bn-BD': 'সাইন আউট', en: 'Sign out' },
  'auth.email': { 'bn-BD': 'ইমেইল', en: 'Email' },
  'auth.password': { 'bn-BD': 'পাসওয়ার্ড', en: 'Password' },
  'auth.language': { 'bn-BD': 'ভাষা', en: 'Language' },
  'auth.invalid': { 'bn-BD': 'লগইন ব্যর্থ হয়েছে', en: 'Sign in failed' },
  'nav.dashboard': { 'bn-BD': 'ড্যাশবোর্ড', en: 'Dashboard' },
  'nav.users': { 'bn-BD': 'ব্যবহারকারী', en: 'Users' },
  'nav.organization': { 'bn-BD': 'সংগঠন', en: 'Organization' },
  'nav.emailQueue': { 'bn-BD': 'ইমেইল সারি', en: 'Email Queue' },
  'nav.localization': { 'bn-BD': 'স্থানীয়করণ', en: 'Localization' },
  'nav.legal': { 'bn-BD': 'আইনগত নিয়ম', en: 'Legal Rules' },
  'nav.audit': { 'bn-BD': 'অডিট', en: 'Audit' },
  'nav.importExport': { 'bn-BD': 'আমদানি/রপ্তানি', en: 'Import/Export' },
  'nav.modules': { 'bn-BD': 'মডিউল', en: 'Modules' },
  'nav.platform': { 'bn-BD': 'প্ল্যাটফর্ম', en: 'Platform' },
  'dashboard.welcome': { 'bn-BD': 'স্বাগতম', en: 'Welcome' },
  'dashboard.summary': { 'bn-BD': 'সারসংক্ষেপ', en: 'Summary' },
  'dashboard.tenant': { 'bn-BD': 'টেন্যান্ট', en: 'Tenant' },
  'dashboard.currency': { 'bn-BD': 'মুদ্রা', en: 'Currency' },
  'dashboard.timezone': { 'bn-BD': 'টাইমজোন', en: 'Timezone' },
  'dashboard.language': { 'bn-BD': 'ডিফল্ট ভাষা', en: 'Default language' },
  'dashboard.plan': { 'bn-BD': 'প্ল্যান', en: 'Plan' },
  'dashboard.users': { 'bn-BD': 'ব্যবহারকারী', en: 'Users' },
  'dashboard.orgUnits': { 'bn-BD': 'সংগঠন ইউনিট', en: 'Organization units' },
  'dashboard.queue': { 'bn-BD': 'ইমেইল সারি', en: 'Email queue' },
  'dashboard.legalRules': { 'bn-BD': 'আইনগত নিয়ম সেট', en: 'Legal rule sets' },
  'dashboard.localizationComplete': { 'bn-BD': 'bn-BD/en সম্পূর্ণ', en: 'bn-BD/en complete' },
  'dashboard.loading': { 'bn-BD': 'লোড হচ্ছে...', en: 'Loading...' },
  'dashboard.refresh': { 'bn-BD': 'রিফ্রেশ', en: 'Refresh' },
  'dashboard.noData': { 'bn-BD': 'কোনো তথ্য নেই', en: 'No data' },
  'dashboard.localizationOk': { 'bn-BD': 'হ্যাঁ', en: 'Yes' },
  'dashboard.localizationIncomplete': { 'bn-BD': 'না', en: 'No' },
  'dashboard.denied': { 'bn-BD': 'প্রবেশ অনুমোদিত নয়', en: 'Access denied' },
  'dashboard.memberships': { 'bn-BD': 'সদস্যপদ', en: 'memberships' },
  'dashboard.platformOnly': {
    'bn-BD': 'শুধুমাত্র প্ল্যাটফর্ম প্রশাসকের জন্য',
    en: 'Platform administrators only',
  },
  'common.save': { 'bn-BD': 'সংরক্ষণ', en: 'Save' },
  'common.cancel': { 'bn-BD': 'বাতিল', en: 'Cancel' },
  'common.status': { 'bn-BD': 'অবস্থা', en: 'Status' },
  'common.name': { 'bn-BD': 'নাম', en: 'Name' },
  'common.code': { 'bn-BD': 'কোড', en: 'Code' },
  'common.subject': { 'bn-BD': 'বিষয়', en: 'Subject' },
  'common.type': { 'bn-BD': 'ধরন', en: 'Type' },
  'common.amount': { 'bn-BD': 'পরিমাণ', en: 'Amount' },
  'common.role': { 'bn-BD': 'ভূমিকা', en: 'Role' },
  'common.email': { 'bn-BD': 'ইমেইল', en: 'Email' },
  'common.locale': { 'bn-BD': 'লোকেল', en: 'Locale' },
  'common.languageSwitch': { 'bn-BD': 'English', en: 'বাংলা' },
};

@Injectable({ providedIn: 'root' })
export class I18nService {
  readonly locale = signal<Locale>('en');
  readonly remoteTranslations = signal<Record<string, string>>({});

  constructor() {
    const saved =
      typeof localStorage !== 'undefined'
        ? (localStorage.getItem('erp.locale') as Locale | null)
        : null;
    if (saved === 'bn-BD' || saved === 'en') this.locale.set(saved);
  }

  setLocale(locale: Locale, persist = true): void {
    this.locale.set(locale);
    if (typeof localStorage !== 'undefined') localStorage.setItem('erp.locale', locale);
    if (persist) void this.persistPreference(locale);
    void this.loadRemoteResources();
  }

  applyUserPreference(preferred: string | null | undefined): void {
    if (typeof localStorage !== 'undefined' && localStorage.getItem('erp.locale')) return;
    if (preferred === 'bn-BD' || preferred === 'en') this.locale.set(preferred);
  }

  toggle(): void {
    this.setLocale(this.locale() === 'en' ? 'bn-BD' : 'en');
  }

  t(key: string): string {
    return (
      this.remoteTranslations()[key] ??
      translations[key]?.[this.locale()] ??
      translations[key]?.en ??
      key
    );
  }

  async loadRemoteResources(): Promise<void> {
    if (typeof localStorage === 'undefined') return;
    const token = localStorage.getItem('erp.token');
    if (!token) return;
    try {
      const locale = this.locale();
      const response = await fetch(
        `/api/v1/localization/resources?module=Core&locale=${encodeURIComponent(locale)}`,
        {
          headers: {
            Accept: 'application/json',
            Authorization: `Bearer ${token}`,
            'Accept-Language': locale,
          },
        },
      );
      if (!response.ok) return;
      const items = (await response.json()) as Array<{
        resourceKey?: string;
        text?: string;
        status?: string;
        version?: number;
      }>;
      const merged: Record<string, string> = {};
      for (const item of items
        .filter((item) => item.status === 'Published' && item.resourceKey)
        .sort((a, b) => (a.version ?? 0) - (b.version ?? 0))) {
        merged[item.resourceKey!] = item.text ?? '';
      }
      this.remoteTranslations.set(merged);
    } catch {
      /* bundled fallback translations remain active */
    }
  }

  private async persistPreference(locale: Locale): Promise<void> {
    if (typeof localStorage === 'undefined') return;
    const token = localStorage.getItem('erp.token');
    if (!token) return;
    try {
      await fetch('/api/v1/users/me/preferences', {
        method: 'PUT',
        headers: {
          'Content-Type': 'application/json',
          Accept: 'application/json',
          Authorization: `Bearer ${token}`,
          'Accept-Language': locale,
        },
        body: JSON.stringify({ language: locale }),
      });
    } catch {
      /* local preference remains persisted until the next signed-in request */
    }
  }
}
