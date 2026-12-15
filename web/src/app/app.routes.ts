import { Routes } from '@angular/router';
import { authGuard, platformGuard } from './auth.guard';
import { LoginComponent } from './login.component';
import { DashboardComponent } from './dashboard.component';
import { PlatformComponent } from './platform.component';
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
      ...sections.map(([path, section]) => ({
        path,
        component: AdminSectionComponent,
        data: { section },
      })),
    ],
  },
  { path: 'platform', component: PlatformComponent, canActivate: [authGuard, platformGuard] },
  { path: '**', redirectTo: 'dashboard' },
];
