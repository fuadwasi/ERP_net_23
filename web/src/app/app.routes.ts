import { Routes } from '@angular/router';
import { authGuard, platformGuard } from './auth.guard';
import { LoginComponent } from './login.component';
import { DashboardComponent } from './dashboard.component';
import { PlatformComponent } from './platform.component';
import { PlatformLayoutComponent } from './platform-layout.component';
import { PlatformTenantsComponent } from './platform-tenants.component';
import { PlatformPlansComponent } from './platform-plans.component';
import { PlatformConfigurationComponent } from './platform-configuration.component';
import { PlatformSupportComponent } from './platform-support.component';
import { PlatformMonitoringComponent } from './platform-monitoring.component';
import { PlatformAuditComponent } from './platform-audit.component';
import { PlatformModulesComponent } from './platform-modules.component';
import { PlatformLocalizationComponent } from './platform-localization.component';
import { PlatformEventLogsComponent } from './platform-event-logs.component';
import { PlatformEventLogDetailComponent } from './platform-event-log-detail.component';
import { PlatformTenantDetailComponent } from './platform-tenant-detail.component';
import { UserProfileComponent } from './user-profile.component';
import { CompanyProfileComponent } from './company-profile.component';
import { GlobalSearchComponent } from './search.component';
import { MyWorkspaceComponent } from './my-workspace.component';
import { AdminLayoutComponent } from './admin-layout.component';
import { AdminSectionComponent } from './admin-section.component';
import { InvitationAcceptComponent, RecoveryComponent } from './auth-pages.component';

const sections = [
  ['users', 'users'],
  ['organization', 'organization'],
  ['roles', 'roles'],
  ['configuration', 'configuration'],
  ['email-queue', 'email-queue'],
  ['localization', 'localization'],
  ['legal', 'legal'],
  ['workflows', 'workflows'],
  ['documents', 'documents'],
  ['numbering', 'numbering'],
  ['jobs', 'jobs'],
  ['integrations', 'integrations'],
  ['entitlements', 'entitlements'],
  ['bulk', 'bulk'],
  ['audit', 'audit'],
  ['support-access', 'support-access'],
  ['notifications', 'notifications'],
  ['modules', 'modules'],
  ['security', 'security'],
] as const;

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
  { path: 'login', component: LoginComponent },
  { path: 'recovery', component: RecoveryComponent },
  { path: 'invitations/accept', component: InvitationAcceptComponent },
  {
    path: '',
    component: AdminLayoutComponent,
    canActivate: [authGuard],
    children: [
      { path: 'dashboard', component: DashboardComponent },
      { path: 'me', component: MyWorkspaceComponent },
      { path: 'company-profile', component: CompanyProfileComponent },
      { path: 'search', component: GlobalSearchComponent },
      { path: 'users/:id', component: UserProfileComponent },
      { path: 'event-logs', component: PlatformEventLogsComponent },
      { path: 'event-logs/:id', component: PlatformEventLogDetailComponent },
      ...sections.map(([path, section]) => ({
        path,
        component: AdminSectionComponent,
        data: { section },
      })),
    ],
  },
  {
    path: 'platform',
    component: PlatformLayoutComponent,
    canActivate: [authGuard, platformGuard],
    children: [
      { path: '', pathMatch: 'full', component: PlatformComponent },
      { path: 'tenants', component: PlatformTenantsComponent },
      { path: 'tenants/:id', component: PlatformTenantDetailComponent },
      { path: 'plans', component: PlatformPlansComponent },
      { path: 'configuration', component: PlatformConfigurationComponent },
      { path: 'support', component: PlatformSupportComponent },
      { path: 'monitoring', component: PlatformMonitoringComponent },
      { path: 'audit', component: PlatformAuditComponent },
      { path: 'modules', component: PlatformModulesComponent },
      { path: 'localization', component: PlatformLocalizationComponent },
      { path: 'event-logs', component: PlatformEventLogsComponent },
      { path: 'event-logs/:id', component: PlatformEventLogDetailComponent },
    ],
  },
  { path: '**', redirectTo: 'dashboard' },
];
