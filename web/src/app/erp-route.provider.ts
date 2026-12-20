import { inject, provideAppInitializer } from '@angular/core';
import { RoutesService } from '@abp/ng.core';

/**
 * Registers the ERP console navigation with ABP's RoutesService. The existing
 * components remain rendered by the Angular compatibility routes while menu
 * metadata and visibility are owned by ABP.
 */
export const ERP_ROUTE_PROVIDER = provideAppInitializer(() => {
  const routes = inject(RoutesService);
  routes.add([
    { name: 'nav.dashboard', path: '/dashboard', order: 1 },
    { name: 'nav.crmDashboard', path: '/crm/dashboard', order: 2 },
    { name: 'nav.crmDeals', path: '/crm/deals', order: 3 },
    { name: 'nav.crmQuotations', path: '/crm/quotations', order: 4 },
    { name: 'nav.crmApprovals', path: '/crm/approvals', order: 5 },
    { name: 'nav.crmReference', path: '/crm/reference', order: 6 },
    { name: 'nav.crmCustomers', path: '/crm/reference/customers', order: 7 },
    { name: 'nav.crmProducts', path: '/crm/reference/products', order: 8 },
    { name: 'nav.crmPriceLists', path: '/crm/reference/price-lists', order: 9 },
    { name: 'nav.crmSalespeople', path: '/crm/reference/salespeople', order: 10 },
    { name: 'nav.crmImport', path: '/crm/reference/import', order: 11 },
    { name: 'nav.crmSettings', path: '/crm/reference/settings', order: 12 },
    { name: 'nav.usersInvites', path: '/users', order: 2 },
    { name: 'nav.organization', path: '/organization', order: 3 },
    { name: 'nav.roles', path: '/roles', order: 4 },
    { name: 'nav.configuration', path: '/configuration', order: 5 },
    { name: 'nav.emailTemplates', path: '/email-queue', order: 6 },
    { name: 'nav.localization', path: '/localization', order: 7 },
    { name: 'nav.legal', path: '/legal', order: 8 },
    { name: 'nav.workflows', path: '/workflows', order: 9 },
    { name: 'nav.documents', path: '/documents', order: 10 },
    { name: 'nav.numbering', path: '/numbering', order: 11 },
    { name: 'nav.jobs', path: '/jobs', order: 12 },
    { name: 'nav.integrations', path: '/integrations', order: 13 },
    { name: 'nav.entitlements', path: '/entitlements', order: 14 },
    { name: 'nav.bulk', path: '/bulk', order: 15 },
    { name: 'nav.auditGov', path: '/audit', order: 16 },
    { name: 'nav.support', path: '/support-access', order: 17 },
    { name: 'nav.notifications', path: '/notifications', order: 18 },
    { name: 'nav.modules', path: '/modules', order: 19 },
    { name: 'nav.security', path: '/security', order: 20 },
    { name: 'nav.platform', path: '/platform', order: 21 },
  ]);
});
