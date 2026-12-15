import { Injectable, inject, signal } from '@angular/core';
import { I18nService, Locale } from './i18n.service';

export interface ApiUser {
  id: string;
  email: string;
  employeeId?: string | null;
  displayName: string;
  preferredLanguage: Locale;
  status: string;
  mfaEnabled: boolean;
  isPlatformAdmin: boolean;
}

export interface LoginResponse {
  accessToken: string;
  refreshToken?: string;
  user: ApiUser;
  tenantId?: string | null;
  membershipId?: string | null;
  sessionId?: string;
}

export interface MembershipInfo {
  tenantId: string;
  tenantCode: string;
  tenantName: string;
  membershipId: string;
  status: string;
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly i18n = inject(I18nService);
  readonly token = signal<string | null>(
    typeof localStorage !== 'undefined' ? localStorage.getItem('erp.token') : null,
  );
  readonly user = signal<ApiUser | null>(this.readUser());
  readonly tenantId = signal<string | null>(
    typeof localStorage !== 'undefined' ? localStorage.getItem('erp.tenantId') : null,
  );

  private readUser(): ApiUser | null {
    if (typeof localStorage === 'undefined') return null;
    try {
      const raw = localStorage.getItem('erp.user');
      return raw ? (JSON.parse(raw) as ApiUser) : null;
    } catch {
      return null;
    }
  }

  private persist(): void {
    if (typeof localStorage === 'undefined') return;
    if (this.token()) localStorage.setItem('erp.token', this.token()!);
    else localStorage.removeItem('erp.token');
    if (this.user()) localStorage.setItem('erp.user', JSON.stringify(this.user()));
    else localStorage.removeItem('erp.user');
    if (this.tenantId()) localStorage.setItem('erp.tenantId', this.tenantId()!);
    else localStorage.removeItem('erp.tenantId');
  }

  async login(email: string, password: string): Promise<LoginResponse> {
    const result = await this.request<LoginResponse>(
      '/auth/login',
      {
        method: 'POST',
        body: JSON.stringify({ identifier: email, password }),
      },
      false,
    );
    this.token.set(result.accessToken);
    this.user.set(result.user);
    this.tenantId.set(result.tenantId ?? null);
    this.persist();
    return result;
  }

  async selectTenant(tenantId: string): Promise<LoginResponse> {
    const result = await this.request<LoginResponse>('/auth/session/tenant', {
      method: 'POST',
      body: JSON.stringify({ tenantId }),
    });
    this.token.set(result.accessToken);
    this.user.set(result.user);
    this.tenantId.set(result.tenantId ?? tenantId);
    this.persist();
    return result;
  }

  async memberships(): Promise<MembershipInfo[]> {
    return this.request<MembershipInfo[]>('/auth/memberships');
  }

  async loginAndSelectFirstTenant(email: string, password: string): Promise<LoginResponse> {
    let result = await this.login(email, password);
    if (!result.tenantId) {
      const memberships = await this.memberships();
      if (memberships.length > 0) result = await this.selectTenant(memberships[0].tenantId);
    }
    return result;
  }

  logout(): void {
    this.token.set(null);
    this.user.set(null);
    this.tenantId.set(null);
    this.persist();
  }

  async get<T>(path: string): Promise<T> {
    return this.request<T>(path);
  }

  async request<T>(path: string, init: RequestInit = {}, authenticated = true): Promise<T> {
    const headers: Record<string, string> = {
      Accept: 'application/json',
      'Accept-Language': this.i18n.locale(),
    };
    if (init.body) headers['Content-Type'] = 'application/json';
    if (authenticated && this.token()) headers['Authorization'] = `Bearer ${this.token()}`;
    const response = await fetch(`/api/v1${path}`, {
      ...init,
      headers: { ...headers, ...(init.headers as Record<string, string> | undefined) },
    });
    if (!response.ok) {
      let message = `${response.status}`;
      let code = 'HTTP_ERROR';
      try {
        const body = await response.json();
        code = body.code ?? code;
        message = body.message ?? message;
      } catch {
        /* ignore parse */
      }
      if (response.status === 401) this.logout();
      throw new Error(`${code}: ${message}`);
    }
    const text = await response.text();
    return (text ? JSON.parse(text) : null) as T;
  }
}
