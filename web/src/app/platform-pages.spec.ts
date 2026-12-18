import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { routes } from './app.routes';
import { PlatformAuditComponent } from './platform-audit.component';
import { PlatformModulesComponent } from './platform-modules.component';
import { PlatformTenantsComponent } from './platform-tenants.component';
import { ModulesService } from './proxy/api/modules.service';
import { PlatformAdminService } from './proxy/api/platform-admin.service';
import { TenantsService } from './proxy/api/tenants.service';

describe('Platform pages server-side paging', () => {
  it('requests paged tenants from the API and changes page', async () => {
    const tenantsProxy = {
      getPlatformTenants: vi.fn(() =>
        of({
          items: [
            {
              id: 't1',
              code: 'DEMO',
              name: 'Demo Tenant',
              status: 'Active',
              country: 'BD',
              currency: 'BDT',
              timeZone: 'Asia/Dhaka',
              planCode: 'Standard',
              maxUsers: 100,
            },
          ],
          page: 1,
          pageSize: 20,
          totalCount: 45,
        }),
      ),
    };
    await TestBed.configureTestingModule({
      imports: [PlatformTenantsComponent],
      providers: [
        provideRouter(routes),
        { provide: TenantsService, useValue: tenantsProxy },
        { provide: PlatformAdminService, useValue: {} },
      ],
    }).compileComponents();
    const fixture = TestBed.createComponent(PlatformTenantsComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    const component = fixture.componentInstance;
    expect(tenantsProxy.getPlatformTenants).toHaveBeenCalledWith(1, 20, undefined);
    expect(component.tenants().length).toBe(1);
    expect(component.totalCount()).toBe(45);
    expect(fixture.nativeElement.textContent).toContain('DEMO');
    component.changePage(2);
    await fixture.whenStable();
    fixture.detectChanges();
    expect(tenantsProxy.getPlatformTenants).toHaveBeenLastCalledWith(2, 20, undefined);
  });

  it('requests paged platform audit rows', async () => {
    const tenantsProxy = {
      getPlatformAudit: vi.fn(() =>
        of({
          items: [
            {
              id: 'a1',
              sequenceNumber: 7,
              action: 'tenant.register',
              resourceType: 'Tenant',
              outcome: 'Success',
              occurredAtUtc: '2026-12-17T00:00:00Z',
            },
          ],
          page: 1,
          pageSize: 20,
          totalCount: 1,
        }),
      ),
    };
    await TestBed.configureTestingModule({
      imports: [PlatformAuditComponent],
      providers: [provideRouter(routes), { provide: TenantsService, useValue: tenantsProxy }],
    }).compileComponents();
    const fixture = TestBed.createComponent(PlatformAuditComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    expect(tenantsProxy.getPlatformAudit).toHaveBeenCalledWith(1, 20);
    expect(fixture.nativeElement.textContent).toContain('tenant.register');
  });

  it('requests paged modules', async () => {
    const modulesProxy = {
      getModules: vi.fn(() =>
        of({
          items: [
            {
              moduleId: 'hr',
              displayName: 'HR',
              version: '1.0.0',
              coreCompatibilityRange: '>=1.0.0',
            },
          ],
          page: 1,
          pageSize: 20,
          totalCount: 1,
        }),
      ),
    };
    await TestBed.configureTestingModule({
      imports: [PlatformModulesComponent],
      providers: [provideRouter(routes), { provide: ModulesService, useValue: modulesProxy }],
    }).compileComponents();
    const fixture = TestBed.createComponent(PlatformModulesComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    expect(modulesProxy.getModules).toHaveBeenCalledWith(1, 20);
    expect(fixture.nativeElement.textContent).toContain('HR');
  });
});
