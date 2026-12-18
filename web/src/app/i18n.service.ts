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
  'nav.crmDeals': { 'bn-BD': 'সিআরএম ডিল', en: 'CRM Deals' },
  'nav.crmApprovals': { 'bn-BD': 'সিআরএম অনুমোদন', en: 'CRM Approvals' },
  'nav.crmDashboard': { 'bn-BD': 'সিআরএম ড্যাশবোর্ড', en: 'CRM Dashboard' },
  'nav.crmReference': { 'bn-BD': 'সিআরএম রেফারেন্স', en: 'CRM Reference' },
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
