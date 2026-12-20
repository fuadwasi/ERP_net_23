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
    'bn-BD':
      'কোনো সক্রিয় টেন্যান্ট সদস্যপদ পাওয়া যায়নি। টেন্যান্টটি স্থগিত বা আপনার সদস্যপদ প্রত্যাহার করা হতে পারে।',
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
  'auth.mfaPrompt': {
    'bn-BD': 'আপনার অথেনটিকেটর অ্যাপ থেকে ৬ সংখ্যার কোড অথবা রিকভারি কোড লিখুন।',
    en: 'Enter the 6-digit code from your authenticator app, or a recovery code.',
  },
  'auth.mfaCodeInput': { 'bn-BD': 'MFA কোড বা রিকভারি কোড', en: 'MFA code or recovery code' },
  'auth.mfaBack': { 'bn-BD': 'সাইন ইনে ফিরুন', en: 'Back to sign in' },
  'auth.mfaInvalid': {
    'bn-BD': 'যাচাইকরণ কোড সঠিক নয়। আবার চেষ্টা করুন।',
    en: 'Invalid verification code. Please try again.',
  },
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
  'nav.myWorkspace': {
    'bn-BD':
      '\u0986\u09ae\u09be\u09b0 \u0993\u09af\u09bc\u09be\u09b0\u09cd\u0995\u09b8\u09cd\u09aa\u09c7\u09b8',
    en: 'My Workspace',
  },
  'nav.crm': { 'bn-BD': 'সিআরএম', en: 'CRM' },
  'nav.crmDeals': { 'bn-BD': 'ডিল', en: 'Deals' },
  'nav.crmQuotations': { 'bn-BD': 'কোটেশন', en: 'Quotations' },
  'nav.crmApprovals': { 'bn-BD': 'অনুমোদন', en: 'Approvals' },
  'nav.crmDashboard': { 'bn-BD': 'পরিচালক ড্যাশবোর্ড', en: 'Director Dashboard' },
  'nav.crmReference': { 'bn-BD': 'রেফারেন্স সারসংক্ষেপ', en: 'Reference Overview' },
  'nav.crmCustomers': { 'bn-BD': 'গ্রাহক', en: 'Customers' },
  'nav.crmProducts': { 'bn-BD': 'পণ্য', en: 'Products' },
  'nav.crmPriceLists': { 'bn-BD': 'মূল্য তালিকা', en: 'Price Lists' },
  'nav.crmSalespeople': { 'bn-BD': 'বিক্রয়কর্মী', en: 'Salespeople' },
  'nav.crmImport': { 'bn-BD': 'আমদানি ও ডেমো ডেটা', en: 'Import & Demo Data' },
  'nav.crmSettings': { 'bn-BD': 'সিআরএম সেটিংস', en: 'CRM Settings' },
  'crm.title': { 'bn-BD': 'সিআরএম কোটেশন ও ডিল ব্যবস্থাপনা', en: 'CRM Quotations & Deal Management' },
  'crm.deals': { 'bn-BD': 'ডিল তালিকা', en: 'Deals' },
  'crm.dealDetail': { 'bn-BD': 'ডিলের বিস্তারিত', en: 'Deal Detail' },
  'crm.quotations': { 'bn-BD': 'কোটেশন', en: 'Quotations' },
  'crm.approvals': { 'bn-BD': 'অনুমোদন অপেক্ষমাণ', en: 'Pending Approvals' },
  'crm.dashboard': { 'bn-BD': 'পরিচালক ড্যাশবোর্ড', en: 'Director Dashboard' },
  'crm.reference': { 'bn-BD': 'রেফারেন্স ও সেটিংস', en: 'Reference & Settings' },
  'crm.newDeal': { 'bn-BD': 'নতুন ডিল', en: 'New Deal' },
  'crm.customer': { 'bn-BD': 'গ্রাহক', en: 'Customer' },
  'crm.owner': { 'bn-BD': 'মালিক বিক্রয়কর্মী', en: 'Owner' },
  'crm.expectedAmount': { 'bn-BD': 'প্রত্যাশিত পরিমাণ', en: 'Expected Amount' },
  'crm.stage': { 'bn-BD': 'পর্যায়', en: 'Stage' },
  'crm.titleField': { 'bn-BD': 'শিরোনাম', en: 'Title' },
  'crm.expectedCloseDate': { 'bn-BD': 'সম্ভাব্য সমাপ্তির তারিখ', en: 'Expected Close Date' },
  'crm.notes': { 'bn-BD': 'নোট', en: 'Notes' },
  'crm.markLost': { 'bn-BD': 'হারানো হিসেবে চিহ্নিত করুন', en: 'Mark Lost' },
  'crm.reason': { 'bn-BD': 'কারণ', en: 'Reason' },
  'crm.reasonText': { 'bn-BD': 'কারণের বিবরণ', en: 'Reason Text' },
  'crm.reassign': { 'bn-BD': 'পুনরায় নিয়োগ', en: 'Reassign' },
  'crm.newOwner': { 'bn-BD': 'নতুন মালিক', en: 'New Owner' },
  'crm.version': { 'bn-BD': 'সংস্করণ', en: 'Version' },
  'crm.status': { 'bn-BD': 'অবস্থা', en: 'Status' },
  'crm.approvalStatus': { 'bn-BD': 'অনুমোদনের অবস্থা', en: 'Approval Status' },
  'crm.total': { 'bn-BD': 'মোট', en: 'Total' },
  'crm.validUntil': { 'bn-BD': 'মেয়াদ শেষ', en: 'Valid Until' },
  'crm.sentAt': { 'bn-BD': 'পাঠানোর সময়', en: 'Sent At' },
  'crm.acceptedAt': { 'bn-BD': 'গ্রহণের সময়', en: 'Accepted At' },
  'crm.lines': { 'bn-BD': 'লাইনসমূহ', en: 'Lines' },
  'crm.product': { 'bn-BD': 'পণ্য', en: 'Product' },
  'crm.quantity': { 'bn-BD': 'পরিমাণ', en: 'Quantity' },
  'crm.unitPrice': { 'bn-BD': 'একক মূল্য', en: 'Unit Price' },
  'crm.lineTotal': { 'bn-BD': 'লাইন মোট', en: 'Line Total' },
  'crm.addLine': { 'bn-BD': 'লাইন যোগ করুন', en: 'Add Line' },
  'crm.remove': { 'bn-BD': 'মুছুন', en: 'Remove' },
  'crm.refreshPreview': { 'bn-BD': 'মূল্য পরিবর্তন দেখুন', en: 'Preview Price Refresh' },
  'crm.refreshApply': { 'bn-BD': 'মূল্য হালনাগাদ করুন', en: 'Apply Price Refresh' },
  'crm.submitApproval': { 'bn-BD': 'অনুমোদনের জন্য পাঠান', en: 'Submit for Approval' },
  'crm.approve': { 'bn-BD': 'অনুমোদন করুন', en: 'Approve' },
  'crm.rejectApproval': { 'bn-BD': 'অনুমোদন প্রত্যাখ্যান', en: 'Reject Approval' },
  'crm.send': { 'bn-BD': 'পাঠান', en: 'Send' },
  'crm.accept': { 'bn-BD': 'গ্রহণ করুন', en: 'Accept' },
  'crm.rejectQuotation': { 'bn-BD': 'প্রত্যাখ্যান করুন', en: 'Reject' },
  'crm.withdraw': { 'bn-BD': 'প্রত্যাহার করুন', en: 'Withdraw' },
  'crm.discard': { 'bn-BD': 'বাতিল করুন', en: 'Discard Draft' },
  'crm.createVersion': { 'bn-BD': 'নতুন সংস্করণ', en: 'Create Version' },
  'crm.downloadPdf': { 'bn-BD': 'পিডিএফ ডাউনলোড', en: 'Download PDF' },
  'crm.audit': { 'bn-BD': 'অডিট ইতিহাস', en: 'Audit History' },
  'crm.comment': { 'bn-BD': 'মন্তব্য', en: 'Comment' },
  'crm.evidenceType': { 'bn-BD': 'প্রমাণের ধরন', en: 'Evidence Type' },
  'crm.evidenceReference': { 'bn-BD': 'প্রমাণের রেফারেন্স', en: 'Evidence Reference' },
  'crm.channel': { 'bn-BD': 'মাধ্যম', en: 'Channel' },
  'crm.note': { 'bn-BD': 'নোট', en: 'Note' },
  'crm.month': { 'bn-BD': 'মাস', en: 'Month' },
  'crm.dealsWon': { 'bn-BD': 'জয়ী ডিল', en: 'Deals Won' },
  'crm.wonValue': { 'bn-BD': 'জয়ী মূল্য', en: 'Won Value' },
  'crm.acceptedOfSent': { 'bn-BD': 'গৃহীত / প্রেরিত', en: 'Accepted / Sent' },
  'crm.outstandingPipeline': { 'bn-BD': 'চলমান পাইপলাইন', en: 'Outstanding Pipeline' },
  'crm.lostByReason': { 'bn-BD': 'কারণ অনুযায়ী হারানো', en: 'Lost by Reason' },
  'crm.needsReassignment': { 'bn-BD': 'পুনরায় নিয়োগ প্রয়োজন', en: 'Needs Reassignment' },
  'crm.drill': { 'bn-BD': 'বিস্তারিত দেখুন', en: 'Drill Down' },
  'crm.customerCode': { 'bn-BD': 'গ্রাহক কোড', en: 'Customer Code' },
  'crm.customerName': { 'bn-BD': 'গ্রাহকের নাম', en: 'Customer Name' },
  'crm.productCode': { 'bn-BD': 'পণ্য কোড', en: 'Product Code' },
  'crm.productName': { 'bn-BD': 'পণ্যের নাম', en: 'Product Name' },
  'crm.priceListCode': { 'bn-BD': 'মূল্য তালিকা কোড', en: 'Price List Code' },
  'crm.priceListName': { 'bn-BD': 'মূল্য তালিকার নাম', en: 'Price List Name' },
  'crm.salespersonCode': { 'bn-BD': 'বিক্রয়কর্মী কোড', en: 'Salesperson Code' },
  'crm.displayName': { 'bn-BD': 'প্রদর্শিত নাম', en: 'Display Name' },
  'crm.active': { 'bn-BD': 'সক্রিয়', en: 'Active' },
  'crm.inactive': { 'bn-BD': 'নিষ্ক্রিয়', en: 'Inactive' },
  'crm.code': { 'bn-BD': 'কোড', en: 'Code' },
  'crm.name': { 'bn-BD': 'নাম', en: 'Name' },
  'crm.phone': { 'bn-BD': 'ফোন', en: 'Phone' },
  'crm.city': { 'bn-BD': 'শহর', en: 'City' },
  'crm.email': { 'bn-BD': 'ইমেইল', en: 'Email' },
  'crm.contactName': { 'bn-BD': 'যোগাযোগের নাম', en: 'Contact Name' },
  'crm.address': { 'bn-BD': 'ঠিকানা', en: 'Address' },
  'crm.unitPriceField': { 'bn-BD': 'একক মূল্য', en: 'Unit Price' },
  'crm.versionField': { 'bn-BD': 'সংস্করণ', en: 'Version' },
  'crm.priceList': { 'bn-BD': 'মূল্য তালিকা', en: 'Price List' },
  'crm.settings': { 'bn-BD': 'সেটিংস', en: 'Settings' },
  'crm.settingsThreshold': { 'bn-BD': 'অনুমোদন সীমা (BDT)', en: 'Approval Threshold (BDT)' },
  'crm.settingsValidity': { 'bn-BD': 'বৈধতা দিন', en: 'Validity Days' },
  'crm.settingsCurrency': { 'bn-BD': 'মুদ্রা', en: 'Currency' },
  'crm.settingsExpiringDays': { 'bn-BD': 'মেয়াদ শেষের সতর্কতা দিন', en: 'Expiring Soon Days' },
  'crm.settingsLifetimeDays': { 'bn-BD': 'আইডেম্পোটেন্সি আয়ু দিন', en: 'Idempotency Lifetime Days' },
  'crm.settingsTerms': { 'bn-BD': 'পিডিএফ শর্তাবলী', en: 'PDF Terms Text' },
  'crm.settingsSelfApproval': {
    'bn-BD': 'একক পরিচালকের স্ব-অনুমোদন',
    en: 'Allow Sole Director Self-Approval',
  },
  'crm.demoData': { 'bn-BD': 'ডেমো ডেটা', en: 'Demo Data' },
  'crm.demoProfile': { 'bn-BD': 'ডেমো প্রোফাইল', en: 'Demo Profile' },
  'crm.seedDemo': { 'bn-BD': 'ডেমো ডেটা তৈরি করুন', en: 'Seed Demo Data' },
  'crm.searchPlaceholder': {
    'bn-BD': 'ডিল নম্বর, শিরোনাম বা গ্রাহক খুঁজুন',
    en: 'Search deal number, title or customer',
  },
  'crm.noData': { 'bn-BD': 'কোনো তথ্য নেই', en: 'No data' },
  'crm.errorTitle': { 'bn-BD': 'ত্রুটি', en: 'Error' },
  'crm.success': { 'bn-BD': 'সফলভাবে সম্পন্ন হয়েছে', en: 'Completed successfully' },
  'crm.loading': { 'bn-BD': 'লোড হচ্ছে...', en: 'Loading...' },
  'crm.customerList': { 'bn-BD': 'গ্রাহক তালিকা', en: 'Customers' },
  'crm.productList': { 'bn-BD': 'পণ্য তালিকা', en: 'Products' },
  'crm.priceListList': { 'bn-BD': 'মূল্য তালিকা', en: 'Price Lists' },
  'crm.priceListItemList': { 'bn-BD': 'মূল্য তালিকার আইটেম', en: 'Price List Items' },
  'crm.salespersonList': { 'bn-BD': 'বিক্রয়কর্মী তালিকা', en: 'Salespeople' },
  'crm.add': { 'bn-BD': 'যোগ করুন', en: 'Add' },
  'crm.dealCreated': { 'bn-BD': 'ডিল তৈরি হয়েছে', en: 'Deal created' },
  'crm.linesRequired': { 'bn-BD': 'পাঠানোর আগে লাইন যোগ করুন', en: 'Add lines before sending' },
  'crm.open': { 'bn-BD': 'খুলুন', en: 'Open' },
  'crm.history': { 'bn-BD': 'ইতিহাস', en: 'History' },
  'crm.amount': { 'bn-BD': 'পরিমাণ', en: 'Amount' },
  'crm.actor': { 'bn-BD': 'ব্যবহারকারী', en: 'Actor' },
  'crm.time': { 'bn-BD': 'সময়', en: 'Time' },
  'crm.description': { 'bn-BD': 'বিবরণ', en: 'Description' },
  'crm.action': { 'bn-BD': 'কার্যক্রম', en: 'Action' },
  'crm.actions': { 'bn-BD': 'কার্যক্রম', en: 'Actions' },
  'crm.dealQuotations': { 'bn-BD': 'ডিলের কোটেশন সংস্করণ', en: 'Deal Quotation Versions' },
  'crm.selectDeal': { 'bn-BD': 'একটি ডিল নির্বাচন করুন', en: 'Select a deal' },
  'crm.addCustomer': { 'bn-BD': 'গ্রাহক যোগ করুন', en: 'Add Customer' },
  'crm.addProduct': { 'bn-BD': 'পণ্য যোগ করুন', en: 'Add Product' },
  'crm.addPriceList': { 'bn-BD': 'মূল্য তালিকা যোগ করুন', en: 'Add Price List' },
  'crm.addPriceListItem': { 'bn-BD': 'মূল্য আইটেম যোগ করুন', en: 'Add Price List Item' },
  'crm.addSalesperson': { 'bn-BD': 'বিক্রয়কর্মী যোগ করুন', en: 'Add Salesperson' },
  'crm.saveSettings': { 'bn-BD': 'সেটিংস সংরক্ষণ', en: 'Save Settings' },
  'crm.versionShort': { 'bn-BD': 'সং.', en: 'V' },
  'crm.approvalDecision': { 'bn-BD': 'অনুমোদনের সিদ্ধান্ত', en: 'Approval Decision' },
  'crm.pdfError': { 'bn-BD': 'পিডিএফ তৈরি করা যায়নি', en: 'Unable to generate PDF' },
  'crm.createQuotation': { 'bn-BD': 'নতুন কোটেশন', en: 'Create Quotation' },
  'crm.dealNumber': { 'bn-BD': 'ডিল নম্বর', en: 'Deal Number' },
  'crm.invalidated': { 'bn-BD': 'অবৈধ', en: 'invalidated' },
  'crm.search': { 'bn-BD': 'খুঁজুন', en: 'Search' },
  'crm.variance': { 'bn-BD': 'পার্থক্য', en: 'Variance' },
  'crm.edit': { 'bn-BD': 'সম্পাদনা', en: 'Edit' },
  'crm.delete': { 'bn-BD': 'মুছুন', en: 'Delete' },
  'crm.bulkImport': { 'bn-BD': 'বাল্ক আমদানি', en: 'Bulk Import' },
  'crm.importType': { 'bn-BD': 'আমদানির ধরন', en: 'Import Type' },
  'crm.file': { 'bn-BD': 'ফাইল', en: 'File' },
  'crm.idempotencyKey': { 'bn-BD': 'আইডেম্পোটেন্সি কী', en: 'Idempotency Key' },
  'crm.dryRun': { 'bn-BD': 'ড্রাই রান', en: 'Dry Run' },
  'crm.import': { 'bn-BD': 'আমদানি করুন', en: 'Import' },
  'crm.userId': { 'bn-BD': 'ব্যবহারকারী আইডি', en: 'User ID' },
  'crm.stageOpen': { 'bn-BD': 'খোলা', en: 'Open' },
  'crm.stageWon': { 'bn-BD': 'জয়ী', en: 'Won' },
  'crm.stageLost': { 'bn-BD': 'হারানো', en: 'Lost' },
  'crm.updatedAt': { 'bn-BD': 'হালনাগাদের সময়', en: 'Updated At' },
  // CRM status, approval and reason labels
  'crm.statusOpen': { 'bn-BD': 'খোলা', en: 'Open' },
  'crm.statusWon': { 'bn-BD': 'জয়ী', en: 'Won' },
  'crm.statusLost': { 'bn-BD': 'হারানো', en: 'Lost' },
  'crm.statusDraft': { 'bn-BD': 'খসড়া', en: 'Draft' },
  'crm.statusSent': { 'bn-BD': 'প্রেরিত', en: 'Sent' },
  'crm.statusAccepted': { 'bn-BD': 'গৃহীত', en: 'Accepted' },
  'crm.statusRejected': { 'bn-BD': 'প্রত্যাখ্যাত', en: 'Rejected' },
  'crm.statusWithdrawn': { 'bn-BD': 'প্রত্যাহৃত', en: 'Withdrawn' },
  'crm.statusExpired': { 'bn-BD': 'মেয়াদোত্তীর্ণ', en: 'Expired' },
  'crm.statusCancelled': { 'bn-BD': 'বাতিল', en: 'Cancelled' },
  'crm.approvalNotRequired': { 'bn-BD': 'প্রয়োজন নেই', en: 'Not required' },
  'crm.approvalPending': { 'bn-BD': 'অপেক্ষমাণ', en: 'Pending' },
  'crm.approvalApproved': { 'bn-BD': 'অনুমোদিত', en: 'Approved' },
  'crm.lostReasonPriceTooHigh': { 'bn-BD': 'মূল্য বেশি', en: 'Price too high' },
  'crm.lostReasonCustomerChoseCompetitor': {
    'bn-BD': 'গ্রাহক প্রতিযোগী বেছে নিয়েছে',
    en: 'Customer chose competitor',
  },
  'crm.lostReasonProjectPostponed': { 'bn-BD': 'প্রকল্প স্থগিত', en: 'Project postponed' },
  'crm.lostReasonNoResponse': { 'bn-BD': 'কোনো সাড়া নেই', en: 'No response' },
  'crm.lostReasonOther': { 'bn-BD': 'অন্যান্য', en: 'Other' },
  'crm.channelSignedCopy': { 'bn-BD': 'স্বাক্ষরিত কপি', en: 'Signed copy' },
  'crm.channelEmail': { 'bn-BD': 'ইমেইল', en: 'Email' },
  'crm.channelPhoneNote': { 'bn-BD': 'ফোন নোট', en: 'Phone note' },
  'crm.channelOther': { 'bn-BD': 'অন্যান্য', en: 'Other' },
  // CRM shared page and workspace labels
  'crm.workspace': { 'bn-BD': 'সিআরএম ওয়ার্কস্পেস', en: 'CRM Workspace' },
  'crm.dealsSubtitle': {
    'bn-BD': 'আপনার পাইপলাইন, মালিক ও ডিলের ধাপ পরিচালনা করুন।',
    en: 'Manage your pipeline, owners and deal milestones.',
  },
  'crm.totalDeals': { 'bn-BD': 'মোট ডিল', en: 'Total Deals' },
  'crm.currentPage': { 'bn-BD': 'বর্তমান পৃষ্ঠা', en: 'Current Page' },
  'crm.customersAvailable': { 'bn-BD': 'গ্রাহক', en: 'Customers' },
  'crm.salespeopleAvailable': { 'bn-BD': 'বিক্রয়কর্মী', en: 'Salespeople' },
  'crm.newDealSubtitle': {
    'bn-BD': 'একটি ডিল তৈরি করুন এবং একজন মালিক নির্ধারণ করুন।',
    en: 'Create a deal and assign it to an owner.',
  },
  'crm.dealBasics': { 'bn-BD': 'ডিলের বিবরণ', en: 'Deal details' },
  'crm.commercialDetails': { 'bn-BD': 'আর্থিক শর্তাবলি', en: 'Commercial terms' },
  'crm.resetFilters': { 'bn-BD': 'রিসেট', en: 'Reset' },
  'crm.viewDeal': { 'bn-BD': 'ডিল দেখুন', en: 'View deal' },
  'crm.allStages': { 'bn-BD': 'সব ধাপ', en: 'All stages' },
  'crm.cancel': { 'bn-BD': 'বাতিল', en: 'Cancel' },
  'crm.quotationsSubtitle': {
    'bn-BD': 'প্রতিটি কোটেশন সংস্করণ, অবস্থা ও মেয়াদ এক জায়গায় দেখুন।',
    en: 'Track every quotation version, status and expiry in one place.',
  },
  'crm.totalQuotations': { 'bn-BD': 'মোট কোটেশন', en: 'Total Quotations' },
  'crm.quotationStatus': { 'bn-BD': 'কোটেশনের অবস্থা', en: 'Quotation status' },
  'crm.allStatuses': { 'bn-BD': 'সব অবস্থা', en: 'All statuses' },
  'crm.sortNewest': { 'bn-BD': 'নতুন আগে', en: 'Newest first' },
  'crm.sortOldest': { 'bn-BD': 'পুরোনো আগে', en: 'Oldest first' },
  'crm.sortAmountHigh': { 'bn-BD': 'সর্বোচ্চ মূল্য', en: 'Highest value' },
  'crm.sortAmountLow': { 'bn-BD': 'সর্বনিম্ন মূল্য', en: 'Lowest value' },
  'crm.lastUpdated': { 'bn-BD': 'সর্বশেষ হালনাগাদ', en: 'Last updated' },
  'crm.openWorkspace': { 'bn-BD': 'কোটেশন খুলুন', en: 'Open quotation' },
  'crm.approvalsSubtitle': {
    'bn-BD': 'সিদ্ধান্তের অপেক্ষায় থাকা উচ্চমূল্যের কোটেশন পর্যালোচনা করুন।',
    en: 'Review high-value quotations waiting for a decision.',
  },
  'crm.pendingQueue': { 'bn-BD': 'অপেক্ষমাণ তালিকা', en: 'Pending in queue' },
  'crm.pendingValue': { 'bn-BD': 'অপেক্ষমাণ মূল্য', en: 'Pending value' },
  'crm.decisionNote': { 'bn-BD': 'সিদ্ধান্তের নোট', en: 'Decision note' },
  'crm.decisionNoteHint': {
    'bn-BD': 'অনুমোদন বা প্রত্যাখ্যানের আগে অনুরোধকারীর জন্য মন্তব্য লিখুন।',
    en: 'Share context for the requester before approving or rejecting.',
  },
  'crm.requester': { 'bn-BD': 'অনুরোধকারী', en: 'Requested by' },
  'crm.viewLines': { 'bn-BD': 'লাইন দেখুন', en: 'View lines' },
  'crm.hideLines': { 'bn-BD': 'লাইন লুকান', en: 'Hide lines' },
  'crm.noPendingApprovals': { 'bn-BD': 'কোনো অপেক্ষমাণ অনুমোদন নেই', en: 'No pending approvals' },
  'crm.noPendingApprovalsHint': {
    'bn-BD': 'সব কাজ সম্পন্ন। নতুন উচ্চমূল্যের কোটেশন এখানে দেখা যাবে।',
    en: 'You are all caught up. New high-value submissions will appear here.',
  },
  'crm.viewQuotation': { 'bn-BD': 'কোটেশন খুলুন', en: 'Open quotation' },
  // CRM dashboard
  'crm.dashboardSubtitle': {
    'bn-BD': 'মাসিক পারফরম্যান্স, পাইপলাইনের স্বাস্থ্য ও বিক্রয় ফলাফল পর্যবেক্ষণ করুন।',
    en: 'Monitor monthly performance, pipeline health and sales outcomes.',
  },
  'crm.monthlyIntelligence': { 'bn-BD': 'মাসিক বিশ্লেষণ', en: 'Monthly intelligence' },
  'crm.wonDealsHint': {
    'bn-BD': 'নির্বাচিত মাসে জয়ী হওয়া ডিল।',
    en: 'Deals closed as Won in the selected month.',
  },
  'crm.wonValueHint': {
    'bn-BD': 'মাসের স্বীকৃত কোটেশনের মোট মূল্য।',
    en: 'Total accepted quotation value for the month.',
  },
  'crm.acceptedOfSentHint': {
    'bn-BD': 'প্রেরিত কোটেশনের তুলনায় গৃহীত কোটেশন।',
    en: 'Accepted quotations compared with sent quotations.',
  },
  'crm.outstandingPipelineHint': {
    'bn-BD': 'সমাপ্তির অপেক্ষায় থাকা চলমান পাইপলাইনের মূল্য।',
    en: 'Open pipeline value awaiting closure.',
  },
  'crm.needsReassignmentHint': {
    'bn-BD': 'যেসব খোলা ডিলের মালিক নিষ্ক্রিয়।',
    en: 'Open deals whose owner is inactive.',
  },
  'crm.monthlySummary': { 'bn-BD': 'মাসিক সারসংক্ষেপ', en: 'Monthly summary' },
  'crm.acceptanceRate': { 'bn-BD': 'গ্রহণের হার', en: 'Acceptance rate' },
  'crm.lostReasonBreakdown': { 'bn-BD': 'হারানোর কারণ বিশ্লেষণ', en: 'Lost reason breakdown' },
  'crm.lostReasonHint': {
    'bn-BD': 'নির্বাচিত মাসে হারানো ডিলের বিতরণ।',
    en: 'Distribution of Lost deals in the selected month.',
  },
  'crm.drillDownTitle': { 'bn-BD': 'বিস্তারিত তালিকা', en: 'Drill-down details' },
  'crm.drillDownHint': {
    'bn-BD': 'নিচের রেকর্ড দেখতে উপরের কোনো সূচক নির্বাচন করুন।',
    en: 'Select a metric above to inspect the underlying records.',
  },
  'crm.applyMonth': { 'bn-BD': 'প্রয়োগ করুন', en: 'Apply' },
  'crm.drillMetric': { 'bn-BD': 'সূচক', en: 'Metric' },
  // CRM deal overview
  'crm.dealOverview': { 'bn-BD': 'ডিলের সারসংক্ষেপ', en: 'Deal overview' },
  'crm.dealOverviewSubtitle': {
    'bn-BD': 'ডিলের শর্ত, কোটেশন সংস্করণ ও জীবনচক্র নিয়ন্ত্রণ।',
    en: 'Deal terms, quotation versions and lifecycle controls.',
  },
  'crm.backToDeals': { 'bn-BD': 'ডিল তালিকায় ফিরুন', en: 'Back to Deals' },
  'crm.viewAudit': { 'bn-BD': 'অডিট দেখুন', en: 'View Audit' },
  'crm.dealSummary': { 'bn-BD': 'ডিলের সারাংশ', en: 'Deal summary' },
  'crm.dealActions': { 'bn-BD': 'ডিলের কার্যক্রম', en: 'Deal actions' },
  'crm.dealActionsHint': {
    'bn-BD': 'খোলা ডিলের জীবনচক্রের কার্যক্রম।',
    en: 'Lifecycle actions for an Open deal.',
  },
  'crm.quotationVersions': { 'bn-BD': 'কোটেশন সংস্করণ', en: 'Quotation versions' },
  'crm.quotationVersionsSubtitle': {
    'bn-BD': 'লাইন দেখতে একটি সংস্করণ খুলুন বা পরবর্তী খসড়া তৈরি করুন।',
    en: 'Open a version to review lines or create the next draft.',
  },
  'crm.noQuotations': { 'bn-BD': 'এখনো কোনো কোটেশন নেই', en: 'No quotations yet' },
  'crm.noQuotationsHint': {
    'bn-BD': 'শুরু করতে এই ডিলের জন্য প্রথম খসড়া কোটেশন তৈরি করুন।',
    en: 'Create the first draft quotation for this deal to get started.',
  },
  'crm.createFirstQuotation': { 'bn-BD': 'প্রথম কোটেশন তৈরি করুন', en: 'Create first quotation' },
  'crm.dealWonSummary': { 'bn-BD': 'ডিল জয়ী', en: 'Deal won' },
  'crm.dealLostSummary': { 'bn-BD': 'ডিল হারানো', en: 'Deal lost' },
  'crm.dealFinalizedHint': {
    'bn-BD': 'এই ডিলটি চূড়ান্ত। কোটেশনের ইতিহাস নিচে দেখা যাবে।',
    en: 'This deal is final. Quotation history remains available below.',
  },
  'crm.wonQuotation': { 'bn-BD': 'জয়ী কোটেশন', en: 'Won quotation' },
  'crm.lostReason': { 'bn-BD': 'হারানোর কারণ', en: 'Lost reason' },
  'crm.markLostHint': {
    'bn-BD': 'কারণসহ ডিলটি হারানো হিসেবে চিহ্নিত করুন। এটি চূড়ান্ত।',
    en: 'Mark the deal as Lost with a reason. This is final.',
  },
  'crm.reassignHint': {
    'bn-BD': 'সক্রিয় বিক্রয়কর্মীর কাছে মালিকানা হস্তান্তর করুন।',
    en: 'Transfer ownership to an active salesperson.',
  },
  'crm.updated': { 'bn-BD': 'হালনাগাদ', en: 'Updated' },
  'crm.expectedClose': { 'bn-BD': 'সম্ভাব্য সমাপ্তি', en: 'Expected close' },
  'crm.notesLabel': { 'bn-BD': 'নোট', en: 'Notes' },
  'crm.ownerInactive': {
    'bn-BD': 'মালিক নিষ্ক্রিয় — ডিলটি পুনরায় নিয়োগ করুন।',
    en: 'Owner is inactive — reassign this deal.',
  },
  'crm.selectReason': { 'bn-BD': 'কারণ নির্বাচন করুন', en: 'Select a reason' },
  'crm.selectOwner': { 'bn-BD': 'মালিক নির্বাচন করুন', en: 'Select owner' },
  // CRM quotation workspace
  'crm.quotationWorkspace': { 'bn-BD': 'কোটেশন ওয়ার্কস্পেস', en: 'Quotation Workspace' },
  'crm.quotationWorkspaceSubtitle': {
    'bn-BD': 'লাইন সম্পাদনা, অনুমোদন ব্যবস্থাপনা ও কোটেশনের জীবনচক্র এগিয়ে নিন।',
    en: 'Edit lines, manage approval and progress the quotation lifecycle.',
  },
  'crm.backToDeal': { 'bn-BD': 'ডিলে ফিরুন', en: 'Back to Deal' },
  'crm.lineItems': { 'bn-BD': 'লাইন আইটেম', en: 'Line items' },
  'crm.lineItemsSubtitle': {
    'bn-BD': 'নির্ধারিত মূল্য তালিকা থেকে মূল্য সংরক্ষণ করা হয়।',
    en: 'Prices are snapshotted from the assigned price list.',
  },
  'crm.addProductLine': { 'bn-BD': 'পণ্যের লাইন যোগ করুন', en: 'Add product line' },
  'crm.priceRefresh': { 'bn-BD': 'মূল্য হালনাগাদ', en: 'Price refresh' },
  'crm.priceRefreshSubtitle': {
    'bn-BD': 'প্রয়োগের আগে হালনাগাদ মূল্য তালিকার মান দেখুন।',
    en: 'Preview updated price-list values before applying them.',
  },
  'crm.workflow': { 'bn-BD': 'কোটেশন কার্যক্রম', en: 'Quotation workflow' },
  'crm.workflowSubtitle': {
    'bn-BD': 'বর্তমান কোটেশন অবস্থার জন্য প্রযোজ্য কার্যক্রম।',
    en: 'Actions available for the current quotation status.',
  },
  'crm.approvalActions': { 'bn-BD': 'অনুমোদন', en: 'Approval' },
  'crm.sendActions': { 'bn-BD': 'কোটেশন প্রেরণ', en: 'Send quotation' },
  'crm.acceptanceActions': { 'bn-BD': 'গ্রহণ ও প্রতিক্রিয়া', en: 'Acceptance & response' },
  'crm.draftHint': {
    'bn-BD': 'কোটেশন সীমা ছাড়ালে অনুমোদনের জন্য পাঠান।',
    en: 'Submit for approval when the quotation exceeds the threshold.',
  },
  'crm.pendingApprovalHint': {
    'bn-BD': 'পাঠানোর আগে পরিচালকের সিদ্ধান্ত প্রয়োজন।',
    en: 'A Director decision is required before this quotation can be sent.',
  },
  'crm.sentHint': {
    'bn-BD': 'গ্রাহকের গ্রহণ প্রমাণ, প্রত্যাখ্যান বা প্রত্যাহার লিপিবদ্ধ করুন।',
    en: 'Record customer acceptance evidence, rejection or withdrawal.',
  },
  'crm.noPreviewDifferences': {
    'bn-BD': 'মূল্য ইতিমধ্যে হালনাগাদ আছে।',
    en: 'Prices are already up to date.',
  },
  'crm.previewTitle': { 'bn-BD': 'মূল্য হালনাগাদ পূর্বদর্শন', en: 'Price refresh preview' },
  'crm.oldPrice': { 'bn-BD': 'পুরোনো মূল্য', en: 'Old price' },
  'crm.newPrice': { 'bn-BD': 'নতুন মূল্য', en: 'New price' },
  'crm.oldTotal': { 'bn-BD': 'পুরোনো মোট', en: 'Old total' },
  'crm.newTotal': { 'bn-BD': 'নতুন মোট', en: 'New total' },
  'crm.addLineHint': {
    'bn-BD': 'পণ্য ও পরিমাণ নির্বাচন করুন। মূল্য সক্রিয় মূল্য তালিকা থেকে নেওয়া হবে।',
    en: 'Select a product and quantity. Prices come from the active price list.',
  },
  'crm.acceptanceEvidence': { 'bn-BD': 'গ্রহণের প্রমাণ', en: 'Acceptance evidence' },
  'crm.acceptanceHint': {
    'bn-BD': 'গ্রহণের আগে একটি রেফারেন্স বা প্রমাণের নোট দিন।',
    en: 'Provide a reference or evidence note before accepting.',
  },
  'crm.withdrawalReason': {
    'bn-BD': 'প্রত্যাহার / প্রত্যাখ্যানের নোট',
    en: 'Withdrawal / rejection note',
  },
  'crm.evidencePlaceholder': {
    'bn-BD': 'যেমন: স্বাক্ষরিত কপির রেফারেন্স',
    en: 'e.g. signed copy reference',
  },
  // CRM audit
  'crm.auditTrail': { 'bn-BD': 'অডিট ট্রেইল', en: 'Audit Trail' },
  'crm.dealAuditSubtitle': {
    'bn-BD': 'এই ডিলে রেকর্ড করা কার্যক্রমের কালানুক্রমিক ইতিহাস।',
    en: 'Chronological history of actions recorded for this deal.',
  },
  'crm.quotationAuditSubtitle': {
    'bn-BD': 'এই কোটেশনে রেকর্ড করা কার্যক্রমের কালানুক্রমিক ইতিহাস।',
    en: 'Chronological history of actions recorded for this quotation.',
  },
  'crm.auditEmpty': {
    'bn-BD': 'এখনো কোনো অডিট ইভেন্ট রেকর্ড হয়নি।',
    en: 'No audit events recorded yet.',
  },
  'crm.auditDetails': { 'bn-BD': 'ইভেন্টের বিবরণ', en: 'Event details' },
  'crm.reload': { 'bn-BD': 'রিলোড করুন', en: 'Reload' },
  'crm.back': { 'bn-BD': 'ফিরুন', en: 'Back' },
  // CRM reference pages
  'crm.referenceSubtitle': {
    'bn-BD': 'সিআরএম মাস্টার ডেটা, মূল্য, আমদানি সরঞ্জাম ও কনফিগারেশন পরিচালনা করুন।',
    en: 'Manage CRM master data, pricing, import tools and configuration.',
  },
  'crm.referenceOverview': { 'bn-BD': 'রেফারেন্স সারসংক্ষেপ', en: 'Reference overview' },
  'crm.referenceOverviewHint': {
    'bn-BD': 'রেকর্ড পরিচালনা করতে একটি মডিউল নির্বাচন করুন।',
    en: 'Choose a module to manage its records.',
  },
  'crm.manage': { 'bn-BD': 'পরিচালনা করুন', en: 'Manage' },
  'crm.customersDesc': {
    'bn-BD': 'গ্রাহক প্রোফাইল, যোগাযোগের বিবরণ ও সক্রিয় অবস্থা।',
    en: 'Customer profiles, contact details and activation status.',
  },
  'crm.productsDesc': {
    'bn-BD': 'কোটেশনের লাইন আইটেমে ব্যবহৃত পণ্য তালিকা।',
    en: 'Product catalogue used in quotation line items.',
  },
  'crm.priceListsDesc': {
    'bn-BD': 'মূল্য তালিকা ও সংস্করণভিত্তিক পণ্যের মূল্য।',
    en: 'Price lists and versioned product pricing.',
  },
  'crm.salespeopleDesc': {
    'bn-BD': 'বিক্রয় দলের সদস্য, ভূমিকা ও সক্রিয় মালিকানা।',
    en: 'Sales team members, roles and active ownership.',
  },
  'crm.importDesc': {
    'bn-BD': 'মাস্টার ডেটা বাল্ক আমদানি ও সুরক্ষিত পরীক্ষামূলক ডেটা তৈরি করুন।',
    en: 'Bulk import master data and seed guarded test scenarios.',
  },
  'crm.settingsDesc': {
    'bn-BD': 'অনুমোদন সীমা, বৈধতা, পিডিএফ শর্ত ও নীতি নিয়ন্ত্রণ।',
    en: 'Approval threshold, validity, PDF terms and policy switches.',
  },
  'crm.records': { 'bn-BD': 'রেকর্ড', en: 'records' },
  'crm.noRecords': { 'bn-BD': 'কোনো রেকর্ড নেই', en: 'No records' },
  'crm.customersSubtitle': {
    'bn-BD': 'সিআরএম ডিলে ব্যবহৃত গ্রাহক অ্যাকাউন্ট পরিচালনা করুন।',
    en: 'Maintain customer accounts used by CRM deals.',
  },
  'crm.productsSubtitle': {
    'bn-BD': 'কোটেশন লাইনের জন্য উপলব্ধ পণ্য পরিচালনা করুন।',
    en: 'Maintain products available for quotation lines.',
  },
  'crm.priceListsSubtitle': {
    'bn-BD': 'মূল্য তালিকা ও মূল্য এন্ট্রি পরিচালনা করুন।',
    en: 'Maintain price lists and price entries.',
  },
  'crm.salespeopleSubtitle': {
    'bn-BD': 'টেন্যান্ট ব্যবহারকারীর সাথে যুক্ত বিক্রয়কর্মী পরিচালনা করুন।',
    en: 'Maintain salespeople mapped to tenant users.',
  },
  'crm.settingsSubtitle': {
    'bn-BD': 'এই টেন্যান্টের জন্য সিআরএম নিয়ম কনফিগার করুন।',
    en: 'Configure CRM rules for this tenant.',
  },
  'crm.importSubtitle': {
    'bn-BD': 'সিআরএম রেফারেন্স ডেটা আমদানি করুন বা ডেমো দৃশ্যকল্প তৈরি করুন।',
    en: 'Import CRM reference data or seed demo scenarios.',
  },
  'crm.addCustomerHint': {
    'bn-BD': 'নতুন গ্রাহক তৈরি করুন বা নির্বাচিত রেকর্ড হালনাগাদ করুন।',
    en: 'Create a new customer or update the selected record.',
  },
  'crm.editCustomer': { 'bn-BD': 'গ্রাহক সম্পাদনা', en: 'Edit customer' },
  'crm.cancelEdit': { 'bn-BD': 'সম্পাদনা বাতিল', en: 'Cancel edit' },
  'crm.saveCustomer': { 'bn-BD': 'গ্রাহক সংরক্ষণ করুন', en: 'Save customer' },
  'crm.activate': { 'bn-BD': 'সক্রিয় করুন', en: 'Activate' },
  'crm.deactivate': { 'bn-BD': 'নিষ্ক্রিয় করুন', en: 'Deactivate' },
  'crm.close': { 'bn-BD': 'বন্ধ করুন', en: 'Close' },
  'crm.addProductHint': {
    'bn-BD': 'নতুন পণ্য তৈরি করুন বা নির্বাচিত রেকর্ড হালনাগাদ করুন।',
    en: 'Create a new product or update the selected record.',
  },
  'crm.editProduct': { 'bn-BD': 'পণ্য সম্পাদনা', en: 'Edit product' },
  'crm.addPriceListHint': {
    'bn-BD': 'নতুন মূল্য তালিকা তৈরি করুন বা নির্বাচিতটি হালনাগাদ করুন।',
    en: 'Create a new price list or update the selected one.',
  },
  'crm.addPriceListItemHint': {
    'bn-BD': 'মূল্য তালিকায় একটি পণ্যের সংস্করণভিত্তিক মূল্য যোগ করুন।',
    en: 'Add a versioned price for a product in a price list.',
  },
  'crm.priceListsTab': { 'bn-BD': 'মূল্য তালিকা', en: 'Price lists' },
  'crm.priceItemsTab': { 'bn-BD': 'মূল্য এন্ট্রি', en: 'Price entries' },
  'crm.addSalespersonHint': {
    'bn-BD': 'নতুন বিক্রয়কর্মী তৈরি করুন বা নির্বাচিতটি হালনাগাদ করুন।',
    en: 'Create a new salesperson or update the selected one.',
  },
  'crm.editSalesperson': { 'bn-BD': 'বিক্রয়কর্মী সম্পাদনা', en: 'Edit salesperson' },
  'crm.settingsApprovalGroup': { 'bn-BD': 'অনুমোদন নীতি', en: 'Approval policy' },
  'crm.settingsValidityGroup': { 'bn-BD': 'কোটেশনের বৈধতা', en: 'Quotation validity' },
  'crm.settingsDocumentGroup': { 'bn-BD': 'নথি ও আইডেম্পোটেন্সি', en: 'Document & idempotency' },
  'crm.settingsInfoTitle': { 'bn-BD': 'নীতি প্রসঙ্গ', en: 'Policy context' },
  'crm.settingsInfoText': {
    'bn-BD':
      'মুদ্রা BDT-তে নির্ধারিত এবং ব্যবসায়িক মাস Asia/Dhaka অনুসরণ করে। সীমা ও বৈধতার মান নতুন কার্যক্রমে সাথে সাথে প্রযোজ্য হবে।',
    en: 'Currency is fixed to BDT and business months use Asia/Dhaka. Threshold and validity values apply to new actions immediately.',
  },
  'crm.importCardTitle': { 'bn-BD': 'রেফারেন্স ডেটা বাল্ক আমদানি', en: 'Bulk import reference data' },
  'crm.importCardHint': {
    'bn-BD': 'CSV বা XLSX ফাইল আপলোড করুন এবং প্রয়োগের আগে ড্রাই রান করতে পারেন।',
    en: 'Upload a CSV or XLSX file and optionally run a dry run before committing.',
  },
  'crm.importResult': { 'bn-BD': 'আমদানির ফলাফল', en: 'Import result' },
  'crm.demoCardTitle': { 'bn-BD': 'সুরক্ষিত ডেমো ডেটা', en: 'Guarded demo data' },
  'crm.demoCardHint': {
    'bn-BD': 'পরিবেশে ডেমো সিডিং চালু থাকলেই কেবল কৃত্রিম দৃশ্যকল্প পাওয়া যাবে।',
    en: 'Synthetic scenarios are available only while environment demo seeding is enabled.',
  },
  'crm.demoWarning': {
    'bn-BD': 'শুধুমাত্র পরীক্ষামূলক পরিবেশে ব্যবহার করুন। বিদ্যমান মার্কার রেকর্ড পুনরাবৃত্ত সিডিং প্রতিরোধ করে।',
    en: 'Use on test environments only. Existing marker records make seeding idempotent.',
  },
  'crm.chooseFile': { 'bn-BD': 'ফাইল নির্বাচন করুন', en: 'Choose file' },
  'crm.noFileSelected': { 'bn-BD': 'কোনো ফাইল নির্বাচিত হয়নি', en: 'No file selected' },
  'crm.create': { 'bn-BD': 'তৈরি করুন', en: 'Create' },
  'crm.update': { 'bn-BD': 'হালনাগাদ করুন', en: 'Update' },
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
