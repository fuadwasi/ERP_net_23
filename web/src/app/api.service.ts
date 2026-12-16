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

export class ApiError extends Error {
  constructor(
    public readonly code: string,
    public readonly status: number,
    message: string,
  ) {
    super(`${code}: ${message}`);
    this.name = 'ApiError';
  }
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

  async login(email: string, password: string, mfaCode?: string): Promise<LoginResponse> {
    const payload: Record<string, string> = { identifier: email, password };
    if (mfaCode) payload['mfaCode'] = mfaCode;
    const result = await this.request<LoginResponse>(
      '/auth/login',
      {
        method: 'POST',
        body: JSON.stringify(payload),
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

  async loginAndSelectFirstTenant(
    email: string,
    password: string,
    mfaCode?: string,
  ): Promise<LoginResponse> {
    let result = await this.login(email, password, mfaCode);
    if (!result.tenantId) {
      const memberships = await this.memberships();
      if (memberships.length > 0) result = await this.selectTenant(memberships[0].tenantId);
    }
    return result;
  }

  private clearSession(): void {
    this.token.set(null);
    this.user.set(null);
    this.tenantId.set(null);
    this.persist();
  }

  async logout(): Promise<void> {
    const currentToken = this.token();
    this.clearSession();
    if (!currentToken) return;
    try {
      await fetch('/api/v1/auth/logout', {
        method: 'POST',
        headers: {
          Authorization: `Bearer ${currentToken}`,
          'Content-Type': 'application/json',
          Accept: 'application/json',
        },
        body: '{}',
      });
    } catch {
      /* local state is already cleared */
    }
  }

  async get<T>(path: string): Promise<T> {
    return this.request<T>(path);
  }

  async getRoot<T>(path: string): Promise<T> {
    const headers: Record<string, string> = { Accept: 'application/json' };
    if (this.token()) headers['Authorization'] = `Bearer ${this.token()}`;
    const response = await fetch(path, { headers });
    if (!response.ok) throw new Error(`HTTP_${response.status}`);
    const text = await response.text();
    return (text ? JSON.parse(text) : null) as T;
  }

  async post<T>(path: string, body: unknown = {}): Promise<T> {
    return this.request<T>(path, { method: 'POST', body: JSON.stringify(body) });
  }

  async put<T>(path: string, body: unknown = {}): Promise<T> {
    return this.request<T>(path, { method: 'PUT', body: JSON.stringify(body) });
  }

  async delete<T>(path: string): Promise<T> {
    return this.request<T>(path, { method: 'DELETE' });
  }

  async upload<T>(path: string, formData: FormData, extraHeaders?: Record<string, string>): Promise<T> {
    return this.request<T>(path, {
      method: 'POST',
      body: formData,
      headers: extraHeaders,
    });
  }

  async download(path: string): Promise<Blob> {
    const headers: Record<string, string> = {};
    if (this.token()) headers['Authorization'] = `Bearer ${this.token()}`;
    const response = await fetch(`/api/v1${path}`, { headers });
    if (!response.ok) {
      if (response.status === 401) this.handleUnauthorized();
      throw new Error(`HTTP_${response.status}`);
    }
    return await response.blob();
  }

  async request<T>(path: string, init: RequestInit = {}, authenticated = true): Promise<T> {
    const headers: Record<string, string> = {
      Accept: 'application/json',
      'Accept-Language': this.i18n.locale(),
    };
    if (typeof init.body === 'string') headers['Content-Type'] = 'application/json';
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
      if (response.status === 401) {
        this.handleUnauthorized(authenticated);
      }
      throw new ApiError(code, response.status, message);
    }
    const text = await response.text();
    return (text ? JSON.parse(text) : null) as T;
  }

  private handleUnauthorized(authenticated = true): void {
    this.clearSession();
    if (
      authenticated &&
      typeof window !== 'undefined' &&
      !window.location.pathname.endsWith('/login')
    ) {
      window.location.assign('/login');
    }
  }
}
