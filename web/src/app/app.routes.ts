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
import { crmGuard } from './crm.guard';
import { CrmDealsComponent } from './crm/crm-deals.component';
import { CrmQuotationsComponent } from './crm/crm-quotations.component';
import { CrmQuotationComponent } from './crm/crm-quotation.component';
import { CrmDealDetailComponent } from './crm/crm-deal-detail.component';
import { CrmAuditComponent } from './crm/crm-audit.component';
import { CrmApprovalsComponent } from './crm/crm-approvals.component';
import { CrmDashboardComponent } from './crm/crm-dashboard.component';
import { CrmReferenceHomeComponent } from './crm/crm-reference-home.component';
import { CrmCustomersComponent } from './crm/crm-customers.component';
import { CrmProductsComponent } from './crm/crm-products.component';
import { CrmPriceListsComponent } from './crm/crm-price-lists.component';
import { CrmSalespeopleComponent } from './crm/crm-salespeople.component';
import { CrmReferenceSettingsComponent } from './crm/crm-reference-settings.component';
import { CrmImportComponent } from './crm/crm-import.component';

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
      { path: 'crm', pathMatch: 'full', redirectTo: 'crm/deals' },
      {
        path: 'crm/dashboard',
        component: CrmDashboardComponent,
        canActivate: [crmGuard],
        data: { crmPermission: 'crm.dashboard.director' },
      },
      {
        path: 'crm/deals',
        component: CrmDealsComponent,
        canActivate: [crmGuard],
        data: { crmPermission: 'crm.deals.read' },
      },
      {
        path: 'crm/quotations',
        component: CrmQuotationsComponent,
        canActivate: [crmGuard],
        data: { crmPermission: 'crm.quotations.read' },
      },
      {
        path: 'crm/deals/:id/quotations/:quotationId/audit',
        component: CrmAuditComponent,
        canActivate: [crmGuard],
        data: { crmPermission: 'crm.deals.read' },
      },
      {
        path: 'crm/deals/:id/quotations/:quotationId',
        component: CrmQuotationComponent,
        canActivate: [crmGuard],
        data: { crmPermission: 'crm.deals.read' },
      },
      {
        path: 'crm/deals/:id/audit',
        component: CrmAuditComponent,
        canActivate: [crmGuard],
        data: { crmPermission: 'crm.deals.read' },
      },
      {
        path: 'crm/deals/:id',
        component: CrmDealDetailComponent,
        canActivate: [crmGuard],
        data: { crmPermission: 'crm.deals.read' },
      },
      {
        path: 'crm/approvals',
        component: CrmApprovalsComponent,
        canActivate: [crmGuard],
        data: { crmPermission: 'crm.quotations.approve' },
      },
      {
        path: 'crm/reference',
        component: CrmReferenceHomeComponent,
        canActivate: [crmGuard],
        data: { crmPermission: 'crm.customers.manage' },
      },
      {
        path: 'crm/reference/customers',
        component: CrmCustomersComponent,
        canActivate: [crmGuard],
        data: { crmPermission: 'crm.customers.manage' },
      },
      {
        path: 'crm/reference/products',
        component: CrmProductsComponent,
        canActivate: [crmGuard],
        data: { crmPermission: 'crm.products.manage' },
      },
      {
        path: 'crm/reference/price-lists',
        component: CrmPriceListsComponent,
        canActivate: [crmGuard],
        data: { crmPermission: 'crm.price_lists.manage' },
      },
      {
        path: 'crm/reference/salespeople',
        component: CrmSalespeopleComponent,
        canActivate: [crmGuard],
        data: { crmPermission: 'crm.salespeople.manage' },
      },
      {
        path: 'crm/reference/import',
        component: CrmImportComponent,
        canActivate: [crmGuard],
        data: { crmPermission: 'crm.demo_data.manage' },
      },
      {
        path: 'crm/reference/settings',
        component: CrmReferenceSettingsComponent,
        canActivate: [crmGuard],
        data: { crmPermission: 'crm.settings.manage' },
      },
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
