import { Injectable } from '@angular/core';

export interface ErpTheme {
  id: string;
  label: string;
  swatches: string[];
}

export const ERP_THEMES: ErpTheme[] = [
  {
    id: 'warm',
    label: 'Warm Amber',
    swatches: ['#200F05', '#9F4E0A', '#E97108', '#5B310B', '#FDBD5B'],
  },
  {
    id: 'indigo',
    label: 'Indigo',
    swatches: ['#122056', '#5B65DC', '#EEEFFD', '#FAFAFD', '#FFFFFF'],
  },
  {
    id: 'ocean',
    label: 'Ocean',
    swatches: ['#003049', '#D62828', '#F77F00', '#FCBF49', '#EAE2B7'],
  },
  {
    id: 'crimson',
    label: 'Crimson Slate',
    swatches: ['#0B090A', '#161A1D', '#BA181B', '#E5383B', '#F5F3F4'],
  },
  {
    id: 'mustard',
    label: 'Mustard Blue',
    swatches: ['#083D77', '#EE964B', '#F4D35E', '#EBEBD3', '#FFFFFF'],
  },
  {
    id: 'teal',
    label: 'Teal Mist',
    swatches: ['#134074', '#13315C', '#0B2545', '#8DA9C4', '#EEF4ED'],
  },
];

@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly storageKey = 'erp.theme';
  current = 'warm';

  constructor() {
    const saved =
      typeof localStorage !== 'undefined' ? localStorage.getItem(this.storageKey) : null;
    this.apply(saved && ERP_THEMES.some((t) => t.id === saved) ? saved : 'warm');
  }

  apply(theme: string, persist = true): void {
    const id = ERP_THEMES.some((t) => t.id === theme) ? theme : 'warm';
    this.current = id;
    if (typeof document !== 'undefined') document.documentElement.setAttribute('data-theme', id);
    if (persist && typeof localStorage !== 'undefined') localStorage.setItem(this.storageKey, id);
  }

  async loadRemote(): Promise<void> {
    if (typeof localStorage === 'undefined') return;
    const token = localStorage.getItem('erp.token');
    if (!token) return;
    try {
      const response = await fetch('/api/app/ui/theme', {
        headers: { Accept: 'application/json', Authorization: `Bearer ${token}` },
      });
      if (!response.ok) return;
      const body = (await response.json()) as { theme?: string };
      if (body.theme) this.apply(body.theme);
    } catch {
      /* local theme remains active */
    }
  }
}
