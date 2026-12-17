import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { ComponentFixture } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ApiError, ApiService, ApiUser, LoginResponse } from './api.service';
import { I18nService } from './i18n.service';
import { LoginComponent } from './login.component';
import { DashboardComponent } from './dashboard.component';
import { PlatformComponent } from './platform.component';
import { authGuard, platformGuard } from './auth.guard';
import { routes } from './app.routes';
import { AuthService as AbpAuthService } from './proxy/api/auth.service';
import { CommunicationService } from './proxy/api/communication.service';
import { LegalService } from './proxy/api/legal.service';
import { LocalizationService } from './proxy/api/localization.service';
import { OrganizationService } from './proxy/api/organization.service';
import { ConfigurationService } from './proxy/api/configuration.service';
import { ModulesService } from './proxy/api/modules.service';
import { SupportAccessService } from './proxy/api/support-access.service';
import { TenantsService } from './proxy/api/tenants.service';
import { UsersService } from './proxy/api/users.service';
import { vi } from 'vitest';

const demoUser: ApiUser = {
  id: '00000000-0000-0000-0000-000000000001',
  email: 'demo@erp.local',
  displayName: 'Demo Administrator',
  preferredLanguage: 'en',
  status: 'Active',
  mfaEnabled: false,
  isPlatformAdmin: false,
};

const loginPayload: LoginResponse = {
  accessToken: 'access-1',
  refreshToken: 'refresh-1',
  user: demoUser,
  tenantId: '11111111-1111-1111-1111-111111111111',
  membershipId: '22222222-2222-2222-2222-222222222222',
  sessionId: '33333333-3333-3333-3333-333333333333',
};

function okResponse(body: unknown): Response {
  return {
    ok: true,
    status: 200,
    text: async () => JSON.stringify(body),
    json: async () => body,
  } as unknown as Response;
}

function errorResponse(status: number, body: unknown): Response {
  return {
    ok: false,
    status,
    text: async () => JSON.stringify(body),
    json: async () => body,
  } as unknown as Response;
}

describe('ApiService', () => {
  let service: ApiService;
  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({ providers: [provideRouter(routes)] });
    service = TestBed.inject(ApiService);
    vi.restoreAllMocks();
  });

  it('logs in, persists state, fetches memberships and selects tenant', async () => {
    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce(okResponse(loginPayload))
      .mockResolvedValueOnce(
        okResponse([
          {
            tenantId: loginPayload.tenantId,
            tenantCode: 'DEMO',
            tenantName: 'Demo',
            membershipId: 'm1',
            status: 'Active',
          },
        ]),
      )
      .mockResolvedValueOnce(okResponse(loginPayload))
      .mockResolvedValueOnce(okResponse(loginPayload));
    vi.stubGlobal('fetch', fetchMock);
    const result = await service.login('demo@erp.local', 'pass');
    expect(result.accessToken).toBe('access-1');
    expect(service.token()).toBe('access-1');
    expect(service.user()?.email).toBe('demo@erp.local');
    const memberships = await service.memberships();
    expect(memberships.length).toBe(1);
    const selected = await service.selectTenant(memberships[0].tenantId);
    expect(selected.tenantId).toBeTruthy();
    await service.request('/users');
    expect(fetchMock).toHaveBeenCalledTimes(4);
  });

  it('selects first membership when login has no tenant', async () => {
    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce(okResponse({ ...loginPayload, tenantId: null, membershipId: null }))
      .mockResolvedValueOnce(
        okResponse([
          {
            tenantId: loginPayload.tenantId,
            tenantCode: 'DEMO',
            tenantName: 'Demo',
            membershipId: 'm1',
            status: 'Active',
          },
        ]),
      )
      .mockResolvedValueOnce(okResponse(loginPayload));
    vi.stubGlobal('fetch', fetchMock);
    const result = await service.loginAndSelectFirstTenant('demo@erp.local', 'pass');
    expect(result.tenantId).toBe(loginPayload.tenantId);
    expect(service.tenantId()).toBe(loginPayload.tenantId);
  });

  it('throws localized error and clears session on 401', async () => {
    vi.stubGlobal(
      'fetch',
      vi
        .fn()
        .mockResolvedValue(
          errorResponse(401, { code: 'UNAUTHENTICATED', message: 'Authentication required' }),
        ),
    );
    await expect(service.request('/users')).rejects.toThrow(
      'UNAUTHENTICATED: Authentication required',
    );
    expect(service.token()).toBeNull();
  });

  it('returns null for empty responses and logs out', async () => {
    service.token.set('x');
    service.user.set(demoUser);
    service.tenantId.set(loginPayload.tenantId!);
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue({
        ok: true,
        status: 204,
        text: async () => '',
        json: async () => null,
      } as unknown as Response),
    );
    await expect(service.get('/empty')).resolves.toBeNull();
    service.logout();
    expect(service.token()).toBeNull();
    expect(service.user()).toBeNull();
    expect(localStorage.getItem('erp.token')).toBeNull();
  });
});

describe('LoginComponent', () => {
  let fixture: ComponentFixture<LoginComponent>;
  let component: LoginComponent;
  beforeEach(async () => {
    localStorage.clear();
    await TestBed.configureTestingModule({
      imports: [LoginComponent],
      providers: [provideRouter(routes)],
    }).compileComponents();
    fixture = TestBed.createComponent(LoginComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('submits credentials and navigates to dashboard', async () => {
    const api = TestBed.inject(ApiService);
    const loginSpy = vi.spyOn(api, 'loginAndSelectFirstTenant').mockResolvedValue(loginPayload);
    const router = TestBed.inject(Router);
    const navSpy = vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
    component.email = 'demo@erp.local';
    component.password = 'secret';
    await component.submit();
    expect(loginSpy).toHaveBeenCalledWith('demo@erp.local', 'secret');
    expect(navSpy).toHaveBeenCalledWith('/dashboard');
    expect(component.error()).toBe('');
  });

  it('navigates platform administrator without a tenant to the platform console', async () => {
    const api = TestBed.inject(ApiService);
    vi.spyOn(api, 'loginAndSelectFirstTenant').mockImplementation(async () => {
      const platformLogin = {
        ...loginPayload,
        tenantId: null,
        membershipId: null,
        user: { ...demoUser, isPlatformAdmin: true },
      };
      api.user.set(platformLogin.user);
      api.tenantId.set(null);
      return platformLogin;
    });
    const router = TestBed.inject(Router);
    const navSpy = vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
    component.email = 'admin@erp.local';
    component.password = 'secret';
    await component.submit();
    expect(navSpy).toHaveBeenCalledWith('/platform');
    expect(component.error()).toBe('');
  });

  it('shows error on failed sign in', async () => {
    const api = TestBed.inject(ApiService);
    vi.spyOn(api, 'loginAndSelectFirstTenant').mockRejectedValue(new Error('bad'));
    component.email = 'demo@erp.local';
    component.password = 'wrong';
    await component.submit();
    expect(component.error()).toBe('Sign in failed');
  });

  it('ignores empty submit', async () => {
    const api = TestBed.inject(ApiService);
    const loginSpy = vi.spyOn(api, 'loginAndSelectFirstTenant');
    await component.submit();
    expect(loginSpy).not.toHaveBeenCalled();
  });

  it('moves to a second MFA step when the backend requires MFA', async () => {
    const api = TestBed.inject(ApiService);
    const loginSpy = vi
      .spyOn(api, 'loginAndSelectFirstTenant')
      .mockRejectedValueOnce(new ApiError('MFA_REQUIRED', 403, 'MFA required'))
      .mockResolvedValueOnce(loginPayload);
    const router = TestBed.inject(Router);
    vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
    component.email = 'admin@radiowavehub.com';
    component.password = 'secret';
    await component.submit();
    expect(component.mfaStep()).toBe(true);
    expect(component.error()).toBe('');
    expect(loginSpy).toHaveBeenCalledWith('admin@radiowavehub.com', 'secret');
    component.mfaCode = '123456';
    await component.submitMfa();
    expect(loginSpy).toHaveBeenLastCalledWith('admin@radiowavehub.com', 'secret', '123456');
    expect(router.navigateByUrl).toHaveBeenCalledWith('/dashboard');
  });

  it('returns from the MFA step to credentials', async () => {
    const api = TestBed.inject(ApiService);
    vi.spyOn(api, 'loginAndSelectFirstTenant').mockRejectedValueOnce(
      new ApiError('MFA_REQUIRED', 403, 'MFA required'),
    );
    component.email = 'admin@radiowavehub.com';
    component.password = 'secret';
    await component.submit();
    expect(component.mfaStep()).toBe(true);
    component.mfaCode = '123456';
    component.backToCredentials();
    expect(component.mfaStep()).toBe(false);
    expect(component.mfaCode).toBe('');
  });
});

describe('DashboardComponent', () => {
  let fixture: ComponentFixture<DashboardComponent>;
  let component: DashboardComponent;
  let api: ApiService;
  let tenantsProxy: { getTenantsCurrentUsage: ReturnType<typeof vi.fn> };
  let usersProxy: { getUsers: ReturnType<typeof vi.fn> };
  let organizationProxy: { getOrgUnits: ReturnType<typeof vi.fn> };
  let communicationProxy: { getEmailQueue: ReturnType<typeof vi.fn> };
  let legalProxy: { getLegalRuleSets: ReturnType<typeof vi.fn> };
  let localizationProxy: { getLocalizationCheck: ReturnType<typeof vi.fn> };
  let authProxy: { getAuthMemberships: ReturnType<typeof vi.fn> };
  beforeEach(async () => {
    localStorage.clear();
    tenantsProxy = {
      getTenantsCurrentUsage: vi.fn(() =>
        of({
          tenantCode: 'DEMO',
          plan: 'Standard',
          currency: 'BDT',
          timeZone: 'Asia/Dhaka',
          defaultLanguage: 'bn-BD',
          supportedLanguages: 'bn-BD,en',
        }),
      ),
    };
    usersProxy = {
      getUsers: vi.fn(() => of([{ id: 'u1', displayName: 'Demo', email: 'demo@erp.local' }])),
    };
    organizationProxy = {
      getOrgUnits: vi.fn(() => of([{ id: 'o1', name: 'Dhaka Head Office', code: 'DHK' }])),
    };
    communicationProxy = {
      getEmailQueue: vi.fn(() => of({ items: [{ id: 'q1', subject: 'Welcome', status: 'Sent' }] })),
    };
    legalProxy = {
      getLegalRuleSets: vi.fn(() =>
        of([{ id: 'l1', name: 'Annual Leave Minimum', jurisdiction: 'BD' }]),
      ),
    };
    localizationProxy = { getLocalizationCheck: vi.fn(() => of({ complete: true })) };
    authProxy = {
      getAuthMemberships: vi.fn(() =>
        of([
          {
            tenantId: loginPayload.tenantId!,
            tenantCode: 'DEMO',
            tenantName: 'Demo',
            membershipId: 'm1',
            status: 'Active',
          },
        ]),
      ),
    };
    await TestBed.configureTestingModule({
      imports: [DashboardComponent],
      providers: [
        provideRouter(routes),
        { provide: TenantsService, useValue: tenantsProxy },
        { provide: UsersService, useValue: usersProxy },
        { provide: OrganizationService, useValue: organizationProxy },
        { provide: CommunicationService, useValue: communicationProxy },
        { provide: LegalService, useValue: legalProxy },
        { provide: LocalizationService, useValue: localizationProxy },
        { provide: AbpAuthService, useValue: authProxy },
      ],
    }).compileComponents();
    api = TestBed.inject(ApiService);
    api.token.set('token');
    api.user.set(demoUser);
    api.tenantId.set(loginPayload.tenantId!);
    fixture = TestBed.createComponent(DashboardComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    await fixture.whenStable();
  });

  it('loads dashboard summary from API', async () => {
    await component.refresh();
    expect(component.usage()?.tenantCode).toBe('DEMO');
    expect(component.users().length).toBe(1);
    expect(component.orgUnits().length).toBe(1);
    expect(component.queue().length).toBe(1);
    expect(component.legalRules().length).toBe(1);
    expect(component.localizationComplete()).toBe(true);
    expect(component.error()).toBe('');
  });

  it('logs out and navigates to login', async () => {
    const router = TestBed.inject(Router);
    const navSpy = vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
    await component.logout();
    expect(navSpy).toHaveBeenCalledWith('/login');
    expect(api.token()).toBeNull();
  });

  it('handles API failures with defaults', async () => {
    tenantsProxy.getTenantsCurrentUsage.mockReturnValue(throwError(() => new Error('network')));
    usersProxy.getUsers.mockReturnValue(throwError(() => new Error('network')));
    organizationProxy.getOrgUnits.mockReturnValue(throwError(() => new Error('network')));
    communicationProxy.getEmailQueue.mockReturnValue(throwError(() => new Error('network')));
    legalProxy.getLegalRuleSets.mockReturnValue(throwError(() => new Error('network')));
    localizationProxy.getLocalizationCheck.mockReturnValue(throwError(() => new Error('network')));
    authProxy.getAuthMemberships.mockReturnValue(throwError(() => new Error('network')));
    await component.refresh();
    expect(component.users()).toEqual([]);
    expect(component.orgUnits()).toEqual([]);
    expect(component.queue()).toEqual([]);
    expect(component.legalRules()).toEqual([]);
    expect(component.localizationComplete()).toBe(false);
  });
});

describe('PlatformComponent and guards', () => {
  beforeEach(() => {
    localStorage.clear();
  });

  it('renders platform administration page', async () => {
    await TestBed.configureTestingModule({
      imports: [PlatformComponent],
      providers: [
        provideRouter(routes),
        {
          provide: TenantsService,
          useValue: {
            getPlatformTenants: vi.fn(() => of([])),
            getPlatformAudit: vi.fn(() => of([])),
            getPlatformTenantsByIdUsage: vi.fn(() => of({})),
            postTenants: vi.fn(() => of({})),
            postTenantsByIdProvision: vi.fn(() => of({})),
            postTenantsByIdDomains: vi.fn(() => of({})),
            postTenantsByIdSuspend: vi.fn(() => of({})),
            postTenantsByIdReactivate: vi.fn(() => of({})),
            postTenantsByIdRetire: vi.fn(() => of({})),
          },
        },
        {
          provide: ModulesService,
          useValue: { getModules: vi.fn(() => of([])) },
        },
        {
          provide: ConfigurationService,
          useValue: { putConfigValues: vi.fn(() => of({})) },
        },
        {
          provide: SupportAccessService,
          useValue: { postPlatformSupportAccessGrants: vi.fn(() => of({})) },
        },
      ],
    }).compileComponents();
    const fixture = TestBed.createComponent(PlatformComponent);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('h1').textContent).toContain('Platform');
  });

  it('enforces auth guard and platform guard', () => {
    TestBed.configureTestingModule({ providers: [provideRouter(routes)] });
    const api = TestBed.inject(ApiService);
    const router = TestBed.inject(Router);
    api.token.set(null);
    api.user.set(null);
    const unauth = TestBed.runInInjectionContext(() => authGuard({} as never, {} as never));
    expect(unauth).not.toBe(true);
    api.token.set('token');
    api.user.set(demoUser);
    expect(TestBed.runInInjectionContext(() => authGuard({} as never, {} as never))).toBe(true);
    const denied = TestBed.runInInjectionContext(() => platformGuard({} as never, {} as never));
    expect(denied).not.toBe(true);
    api.user.set({ ...demoUser, isPlatformAdmin: true });
    expect(TestBed.runInInjectionContext(() => platformGuard({} as never, {} as never))).toBe(true);
    expect(router).toBeTruthy();
  });

  it('resolves translations for both locales', () => {
    const i18n = TestBed.inject(I18nService);
    i18n.setLocale('bn-BD');
    expect(i18n.t('dashboard.welcome')).toBe('স্বাগতম');
    i18n.setLocale('en');
    expect(i18n.t('dashboard.welcome')).toBe('Welcome');
  });
});
