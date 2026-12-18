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

  private normalizeTokens(raw: Record<string, unknown>): LoginResponse {
    const result = {
      accessToken: (raw['accessToken'] ?? raw['access_token']) as string,
      refreshToken: (raw['refreshToken'] ?? raw['refresh_token']) as string | undefined,
      user: raw['user'] as ApiUser,
      tenantId: (raw['tenantId'] ?? raw['tenant_id']) as string | null | undefined,
      membershipId: (raw['membershipId'] ?? raw['membership_id']) as string | null | undefined,
      sessionId: (raw['sessionId'] ?? raw['session_id']) as string | undefined,
    };
    if (!result.accessToken || !result.user) {
      throw new ApiError('INVALID_TOKEN_RESPONSE', 500, 'Token response is incomplete.');
    }
    return result;
  }

  async login(
    email: string,
    password: string,
    mfaCode?: string,
    rememberMe = false,
  ): Promise<LoginResponse> {
    const form = new URLSearchParams();
    form.set('grant_type', 'password');
    form.set('username', email);
    form.set('password', password);
    if (mfaCode) form.set('mfa_code', mfaCode);
    if (rememberMe) form.set('remember_me', 'true');
    const raw = await this.requestRoot<Record<string, unknown>>(
      '/connect/token',
      {
        method: 'POST',
        headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
        body: form.toString(),
      },
      false,
    );
    const result = this.normalizeTokens(raw);
    this.token.set(result.accessToken);
    this.user.set(result.user);
    this.tenantId.set(result.tenantId ?? null);
    this.persist();
    return result;
  }

  async selectTenant(tenantId: string): Promise<LoginResponse> {
    const raw = await this.requestRoot<Record<string, unknown>>('/connect/session/tenant', {
      method: 'POST',
      body: JSON.stringify({ tenantId }),
    });
    const result = this.normalizeTokens(raw);
    this.token.set(result.accessToken);
    this.user.set(result.user);
    this.tenantId.set(result.tenantId ?? tenantId);
    this.persist();
    return result;
  }

  async memberships(): Promise<MembershipInfo[]> {
    return this.requestRoot<MembershipInfo[]>('/connect/memberships');
  }

  async loginAndSelectFirstTenant(
    email: string,
    password: string,
    mfaCode?: string,
    rememberMe = false,
  ): Promise<LoginResponse> {
    let result = await this.login(email, password, mfaCode, rememberMe);
    if (!result.tenantId) {
      const memberships = await this.memberships();
      if (memberships.length > 0) {
        result = await this.selectTenant(memberships[0].tenantId);
      } else if (!result.user?.isPlatformAdmin) {
        await this.logout();
        throw new ApiError(
          'NO_ACTIVE_TENANT',
          403,
          'No active tenant membership was found. The tenant may be suspended.',
        );
      }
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
      await fetch('/connect/logout', {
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

  async getMyWorkspace<T>(): Promise<T> {
    return this.request<T>('/me/workspace');
  }

  async getMyProfile<T>(): Promise<T> {
    return this.request<T>('/me/profile');
  }

  async getMyLeaveApprovals<T>(): Promise<T> {
    return this.request<T>('/me/leave-approvals');
  }

  async postMyLeaveRequest<T>(body: unknown): Promise<T> {
    return this.request<T>('/me/leave-requests', { method: 'POST', body: JSON.stringify(body) });
  }

  async postMyLeaveDecision<T>(id: string, approve: boolean, body: unknown): Promise<T> {
    return this.request<T>(`/me/leave-approvals/${id}/${approve ? 'approve' : 'reject'}`, {
      method: 'POST',
      body: JSON.stringify(body),
    });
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

  async upload<T>(
    path: string,
    formData: FormData,
    extraHeaders?: Record<string, string>,
  ): Promise<T> {
    return this.request<T>(path, {
      method: 'POST',
      body: formData,
      headers: extraHeaders,
    });
  }

  async download(path: string): Promise<Blob> {
    const headers: Record<string, string> = {};
    if (this.token()) headers['Authorization'] = `Bearer ${this.token()}`;
    const response = await fetch(`/api/app${path}`, { headers });
    if (!response.ok) {
      if (response.status === 401) this.handleUnauthorized();
      throw new Error(`HTTP_${response.status}`);
    }
    return await response.blob();
  }

  async request<T>(path: string, init: RequestInit = {}, authenticated = true): Promise<T> {
    return this.fetchJson<T>(`/api/app${path}`, init, authenticated);
  }

  private async requestRoot<T>(
    path: string,
    init: RequestInit = {},
    authenticated = true,
  ): Promise<T> {
    return this.fetchJson<T>(path, init, authenticated);
  }

  private async fetchJson<T>(
    url: string,
    init: RequestInit = {},
    authenticated = true,
  ): Promise<T> {
    const headers: Record<string, string> = {
      Accept: 'application/json',
      'Accept-Language': this.i18n.locale(),
    };
    if (
      typeof init.body === 'string' &&
      !(init.headers as Record<string, string> | undefined)?.['Content-Type']
    ) {
      headers['Content-Type'] = 'application/json';
    }
    if (authenticated && this.token()) headers['Authorization'] = `Bearer ${this.token()}`;
    const response = await fetch(url, {
      ...init,
      headers: { ...headers, ...(init.headers as Record<string, string> | undefined) },
    });
    if (!response.ok) {
      let message = `${response.status}`;
      let code = 'HTTP_ERROR';
      try {
        const body = await response.json();
        code = body.code ?? body.error ?? code;
        message = body.message ?? body.error_description ?? message;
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

  handleUnauthorized(authenticated = true): void {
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
