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
  'auth.noActiveTenant': {
    'bn-BD': 'কোনো সক্রিয় টেন্যান্ট সদস্যপদ পাওয়া যায়নি। টেন্যান্টটি স্থগিত বা আপনার সদস্যপদ প্রত্যাহার করা হতে পারে।',
    en: 'No active tenant membership was found. The tenant may be suspended or your membership was revoked.',
  },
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
    'bn-BD': 'শুধুমাত্র প্ল্যাটফর্ম প্রশাসকদের জন্য',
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
  'nav.usersInvites': { 'bn-BD': 'ব্যবহারকারী ও আমন্ত্রণ', en: 'Users & Invitations' },
  'nav.roles': { 'bn-BD': 'ভূমিকা ও অনুমতি', en: 'Roles & Permissions' },
  'nav.configuration': { 'bn-BD': 'কনফিগারেশন ও সিক্রেট', en: 'Configuration & Secrets' },
  'nav.emailTemplates': { 'bn-BD': 'ইমেইল সারি ও টেমপ্লেট', en: 'Email Queue & Templates' },
  'nav.workflows': { 'bn-BD': 'ওয়ার্কফ্লো', en: 'Workflows' },
  'nav.documents': { 'bn-BD': 'নথিপত্র', en: 'Documents' },
  'nav.numbering': { 'bn-BD': 'নম্বর সিকোয়েন্স', en: 'Numbering' },
  'nav.jobs': { 'bn-BD': 'নির্ধারিত কাজ', en: 'Scheduled Jobs' },
  'nav.integrations': { 'bn-BD': 'ইন্টিগ্রেশন ও ওয়েবহুক', en: 'Integrations & Webhooks' },
  'nav.entitlements': { 'bn-BD': 'এনটাইটেলমেন্ট', en: 'Entitlements' },
  'nav.bulk': { 'bn-BD': 'বাল্ক ইমপোর্ট/এক্সপোর্ট', en: 'Bulk Import/Export' },
  'nav.auditGov': { 'bn-BD': 'অডিট ও গভর্নেন্স', en: 'Audit & Governance' },
  'nav.support': { 'bn-BD': 'সাপোর্ট অ্যাক্সেস', en: 'Support Access' },
  'nav.notifications': { 'bn-BD': 'বিজ্ঞপ্তি', en: 'Notifications' },
  'nav.security': { 'bn-BD': 'নিরাপত্তা ও MFA', en: 'Security & MFA' },
  'nav.platformDashboard': { 'bn-BD': 'প্ল্যাটফর্ম ড্যাশবোর্ড', en: 'Platform Dashboard' },
  'nav.platformTenants': { 'bn-BD': 'টেন্যান্ট ও অনবোর্ডিং', en: 'Tenants / Onboarding' },
  'nav.platformPlans': { 'bn-BD': 'প্ল্যান ও এনটাইটেলমেন্ট', en: 'Plans & Entitlements' },
  'nav.platformConfig': { 'bn-BD': 'গ্লোবাল কনফিগ', en: 'Global Config' },
  'nav.platformSupport': { 'bn-BD': 'সাপোর্ট অ্যাক্সেস অনুদান', en: 'Support Access Grants' },
  'nav.platformMonitoring': { 'bn-BD': 'অবকাঠামো মনিটরিং', en: 'Infrastructure Monitoring' },
  'nav.platformAudit': { 'bn-BD': 'প্ল্যাটফর্ম অডিট', en: 'Platform Audit' },
  'nav.platformModules': { 'bn-BD': 'মডিউল রেজিস্ট্রি', en: 'Modules' },
  'nav.backToTenant': { 'bn-BD': 'টেন্যান্ট কনসোলে ফিরুন', en: 'Back to Tenant Console' },
  'auth.identifier': { 'bn-BD': 'ইমেইল / কর্মচারী আইডি', en: 'Email / Employee ID' },
  'auth.mfaCode': { 'bn-BD': 'MFA কোড (প্রযোজ্য হলে)', en: 'MFA code (if enabled)' },
  'auth.forgot': { 'bn-BD': 'পাসওয়ার্ড পুনরুদ্ধার', en: 'Password recovery' },
  'auth.inviteAccept': { 'bn-BD': 'আমন্ত্রণ গ্রহণ করুন', en: 'Accept invitation' },
  'auth.mfaTitle': { 'bn-BD': 'দুই-ধাপ যাচাইকরণ', en: 'Two-factor verification' },
  'auth.mfaPrompt': { 'bn-BD': 'আপনার অথেনটিকেটর অ্যাপ থেকে ৬ সংখ্যার কোড অথবা রিকভারি কোড লিখুন।', en: 'Enter the 6-digit code from your authenticator app, or a recovery code.' },
  'auth.mfaCodeInput': { 'bn-BD': 'MFA কোড বা রিকভারি কোড', en: 'MFA code or recovery code' },
  'auth.mfaBack': { 'bn-BD': 'সাইন ইনে ফিরুন', en: 'Back to sign in' },
  'auth.mfaInvalid': { 'bn-BD': 'যাচাইকরণ কোড সঠিক নয়। আবার চেষ্টা করুন।', en: 'Invalid verification code. Please try again.' },
  'auth.enrollMfa': { 'bn-BD': 'MFA নথিভুক্ত করুন', en: 'Enroll MFA' },
  'auth.verifyMfa': { 'bn-BD': 'MFA যাচাই করুন', en: 'Verify MFA' },
  'dashboard.localTime': { 'bn-BD': 'স্থানীয় সময় (Asia/Dhaka)', en: 'Local time (Asia/Dhaka)' },
  'dashboard.lastUpdated': { 'bn-BD': 'সর্বশেষ হালনাগাদ', en: 'Last updated' },
  'common.actions': { 'bn-BD': 'কার্যক্রম', en: 'Actions' },
  'common.create': { 'bn-BD': 'তৈরি করুন', en: 'Create' },
  'common.refresh': { 'bn-BD': 'হালনাগাদ', en: 'Refresh' },
  'common.noData': { 'bn-BD': 'কোনো তথ্য নেই', en: 'No data' },
  'common.loading': { 'bn-BD': 'লোড হচ্ছে...', en: 'Loading...' },
  'common.select': { 'bn-BD': 'নির্বাচন করুন', en: 'Select' },
  'common.id': { 'bn-BD': 'আইডি', en: 'ID' },
  'common.description': { 'bn-BD': 'বিবরণ', en: 'Description' },
  'common.active': { 'bn-BD': 'সক্রিয়', en: 'Active' },
  'common.date': { 'bn-BD': 'তারিখ', en: 'Date' },
  'common.currency': { 'bn-BD': 'মুদ্রা', en: 'Currency' },
  'common.module': { 'bn-BD': 'মডিউল', en: 'Module' },
  'common.key': { 'bn-BD': 'কী', en: 'Key' },
  'common.value': { 'bn-BD': 'মান', en: 'Value' },
  'common.file': { 'bn-BD': 'ফাইল', en: 'File' },
  'common.password': { 'bn-BD': 'পাসওয়ার্ড', en: 'Password' },
  'common.upload': { 'bn-BD': 'আপলোড', en: 'Upload' },
  'common.download': { 'bn-BD': 'ডাউনলোড', en: 'Download' },
  'common.publish': { 'bn-BD': 'প্রকাশ', en: 'Publish' },
  'common.retire': { 'bn-BD': 'অবসর', en: 'Retire' },
  'common.delete': { 'bn-BD': 'মুছে ফেলুন', en: 'Delete' },
  'common.execute': { 'bn-BD': 'চালান', en: 'Execute' },
  'common.verify': { 'bn-BD': 'যাচাই', en: 'Verify' },
  'common.open': { 'bn-BD': 'খুলুন', en: 'Open' },
  'common.approve': { 'bn-BD': 'অনুমোদন', en: 'Approve' },
  'common.reject': { 'bn-BD': 'প্রত্যাখ্যান', en: 'Reject' },
  'common.rotate': { 'bn-BD': 'রোটেট', en: 'Rotate' },
  'common.suspend': { 'bn-BD': 'স্থগিত', en: 'Suspend' },
  'common.disable': { 'bn-BD': 'নিষ্ক্রিয়', en: 'Disable' },
  'common.reactivate': { 'bn-BD': 'পুনঃসক্রিয়', en: 'Reactivate' },
  'common.terminate': { 'bn-BD': 'সমাপ্ত', en: 'Terminate' },
  'common.cancelItem': { 'bn-BD': 'বাতিল', en: 'Cancel' },
  'common.retry': { 'bn-BD': 'পুনঃচেষ্টা', en: 'Retry' },
  'common.search': { 'bn-BD': 'অনুসন্ধান', en: 'Search' },
  'common.previous': { 'bn-BD': 'পূর্ববর্তী', en: 'Previous' },
  'common.next': { 'bn-BD': 'পরবর্তী', en: 'Next' },
  'common.page': { 'bn-BD': 'পৃষ্ঠা', en: 'Page' },
  'common.of': { 'bn-BD': 'এর', en: 'of' },
  'common.total': { 'bn-BD': 'মোট', en: 'Total' },

  'nav.companyProfile': { 'bn-BD': 'কোম্পানি প্রোফাইল ও ঠিকানা', en: 'Company Profile & Addresses' },
  'nav.eventLogs': { 'bn-BD': 'ইভেন্ট লগ', en: 'Event Logs' },
  'nav.platformLocalization': { 'bn-BD': 'স্থানীয়করণ', en: 'Localization' },
  'nav.platformEventLogs': { 'bn-BD': 'ইভেন্ট লগ', en: 'Event Logs' },
  'dashboard.viewAll': { 'bn-BD': 'সব দেখুন', en: 'View all' },
  'header.searchPlaceholder': { 'bn-BD': 'অনুসন্ধান...', en: 'Search...' },
  'header.globalSearch': { 'bn-BD': 'গ্লোবাল অনুসন্ধান', en: 'Global search' },
  'header.notifications': { 'bn-BD': 'বিজ্ঞপ্তি', en: 'Notifications' },
  'header.unreadNotifications': { 'bn-BD': 'অপঠিত বিজ্ঞপ্তি', en: 'Unread notifications' },
  'nav.myWorkspace': { 'bn-BD': '\u0986\u09ae\u09be\u09b0 \u0993\u09af\u09bc\u09be\u09b0\u09cd\u0995\u09b8\u09cd\u09aa\u09c7\u09b8', en: 'My Workspace' },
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
    // Drop previous-locale remote overrides immediately so bundled translations
    // switch atomically while the new locale resources are fetched.
    this.remoteTranslations.set({});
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
    const tenantId = localStorage.getItem('erp.tenantId');
    if (!token || !tenantId) return;
    try {
      const locale = this.locale();
      const response = await fetch(
        `/api/app/localization/resources?module=Core&locale=${encodeURIComponent(locale)}`,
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
      if (locale !== this.locale()) return;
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
      await fetch('/api/app/users/me/preferences', {
        method: 'PUT',
        headers: {
          'Content-Type': 'application/json',
          Accept: 'application/json',
          Authorization: `Bearer ${token}`,
        },
        body: JSON.stringify({ language: locale }),
      });
    } catch {
      /* local preference remains persisted until the next signed-in request */
    }
  }
}
