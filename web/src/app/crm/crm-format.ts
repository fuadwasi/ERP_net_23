export function formatLakh(value: number | string | null | undefined, locale = 'en'): string {
  const numeric = Number(value ?? 0);
  if (!Number.isFinite(numeric)) return locale === 'bn-BD' ? '\u09F3 0' : 'BDT 0';
  const negative = numeric < 0;
  const absolute = Math.abs(numeric);
  const fixed = absolute.toFixed(2);
  const [whole, fraction] = fixed.split('.');
  let grouped: string;
  if (whole.length <= 3) grouped = whole;
  else {
    const lastThree = whole.slice(-3);
    const rest = whole.slice(0, -3);
    const parts: string[] = [];
    let remaining = rest;
    while (remaining.length > 2) {
      parts.unshift(remaining.slice(-2));
      remaining = remaining.slice(0, -2);
    }
    if (remaining.length) parts.unshift(remaining);
    grouped = parts.join(',') + ',' + lastThree;
  }
  if (fraction !== '00') grouped += '.' + fraction;
  const banglaDigits = [
    '\u09E6',
    '\u09E7',
    '\u09E8',
    '\u09E9',
    '\u09EA',
    '\u09EB',
    '\u09EC',
    '\u09ED',
    '\u09EE',
    '\u09EF',
  ];
  if (locale === 'bn-BD') grouped = grouped.replace(/[0-9]/g, (d) => banglaDigits[Number(d)]);
  const prefix = locale === 'bn-BD' ? '\u09F3' : 'BDT ';
  return (negative ? '-' : '') + prefix + grouped;
}

export function formatDhaka(utc: string | null | undefined, locale = 'en'): string {
  if (!utc) return '-';
  const date = new Date(utc);
  if (Number.isNaN(date.getTime())) return utc;
  const text = date.toLocaleString('en-GB', {
    timeZone: 'Asia/Dhaka',
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
    hour12: false,
  });
  if (locale !== 'bn-BD') return text;
  const banglaDigits = [
    '\u09E6',
    '\u09E7',
    '\u09E8',
    '\u09E9',
    '\u09EA',
    '\u09EB',
    '\u09EC',
    '\u09ED',
    '\u09EE',
    '\u09EF',
  ];
  return text.replace(/[0-9]/g, (d) => banglaDigits[Number(d)]);
}

export function errorMessage(error: unknown): string {
  const e = error as { message?: string; error?: { message?: string }; code?: string };
  return e?.error?.message ?? e?.message ?? 'Request failed';
}

const STATUS_KEYS: Record<string, string> = {
  open: 'crm.statusOpen',
  won: 'crm.statusWon',
  lost: 'crm.statusLost',
  draft: 'crm.statusDraft',
  sent: 'crm.statusSent',
  accepted: 'crm.statusAccepted',
  rejected: 'crm.statusRejected',
  withdrawn: 'crm.statusWithdrawn',
  expired: 'crm.statusExpired',
  cancelled: 'crm.statusCancelled',
  notrequired: 'crm.approvalNotRequired',
  pending: 'crm.approvalPending',
  approved: 'crm.approvalApproved',
  active: 'crm.active',
  inactive: 'crm.inactive',
};

export function statusKey(value: string | null | undefined): string {
  if (!value) return '';
  return STATUS_KEYS[String(value).toLowerCase()] ?? '';
}

export type StatusTone = 'success' | 'warning' | 'danger' | 'info' | 'neutral';

export function statusTone(value: string | null | undefined): StatusTone {
  switch (String(value ?? '').toLowerCase()) {
    case 'won':
    case 'accepted':
    case 'approved':
    case 'active':
      return 'success';
    case 'open':
    case 'draft':
    case 'pending':
      return 'warning';
    case 'lost':
    case 'rejected':
    case 'cancelled':
    case 'expired':
    case 'inactive':
      return 'danger';
    case 'sent':
      return 'info';
    default:
      return 'neutral';
  }
}

export function initials(name: string | null | undefined): string {
  const parts = String(name ?? '')
    .trim()
    .split(/\s+/)
    .filter(Boolean);
  if (!parts.length) return '?';
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase();
  return (parts[0][0] + parts[parts.length - 1][0]).toUpperCase();
}

export function percent(
  numerator: number | null | undefined,
  denominator: number | null | undefined,
): number {
  const top = Number(numerator ?? 0);
  const bottom = Number(denominator ?? 0);
  if (!Number.isFinite(top) || !Number.isFinite(bottom) || bottom <= 0) return 0;
  return Math.max(0, Math.min(100, Math.round((top / bottom) * 1000) / 10));
}

export const LOST_REASON_KEYS: Record<string, string> = {
  PriceTooHigh: 'crm.lostReasonPriceTooHigh',
  CustomerChoseCompetitor: 'crm.lostReasonCustomerChoseCompetitor',
  ProjectPostponed: 'crm.lostReasonProjectPostponed',
  NoResponse: 'crm.lostReasonNoResponse',
  Other: 'crm.lostReasonOther',
};

export const ACCEPTANCE_CHANNELS = ['SignedCopy', 'Email', 'PhoneNote', 'Other'] as const;

export const ACCEPTANCE_CHANNEL_KEYS: Record<string, string> = {
  SignedCopy: 'crm.channelSignedCopy',
  Email: 'crm.channelEmail',
  PhoneNote: 'crm.channelPhoneNote',
  Other: 'crm.channelOther',
};
