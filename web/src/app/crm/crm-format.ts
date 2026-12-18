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
  const text = date.toLocaleString(locale === 'bn-BD' ? 'en-GB' : 'en-GB', {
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
