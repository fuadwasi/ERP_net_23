import { Environment } from '@abp/ng.core';

const baseUrl = typeof window !== 'undefined' ? window.location.origin : 'http://localhost:4200';

export const environment = {
  production: false,
  application: {
    baseUrl,
    name: 'ERP Core Platform',
    logoUrl: '',
  },
  oAuthConfig: {
    issuer: baseUrl,
    redirectUri: baseUrl,
    clientId: 'ERP_Core_Platform',
    responseType: 'code',
    scope: 'openid profile email',
    requireHttps: false,
  },
  apis: {
    default: {
      url: baseUrl,
      rootNamespace: 'Erp',
    },
  },
  localization: {
    defaultResourceName: 'Erp',
  },
} as Environment;
