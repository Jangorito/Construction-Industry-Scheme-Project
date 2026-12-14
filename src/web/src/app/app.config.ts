import { ApplicationConfig, inject, provideAppInitializer, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient } from '@angular/common/http';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { firstValueFrom } from 'rxjs';

import { routes } from './app.routes';
import { InvoiceStore } from './core/state/invoice-store';

// Summary:
// The frontend's "Program.cs": app-wide setup.
// - provideBrowserGlobalErrorListeners: report uncaught errors
// - provideRouter(routes, withComponentInputBinding): page navigation; URL
//   values like :id are passed into components as inputs
// - provideHttpClient: lets services call the backend
// - provideAppInitializer: before ANY page shows, load all invoices once
//   (InvoiceStore.loadInvoices → GET /api/invoices), so every page and the
//   invoice-exists guard can rely on the data being there.

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes, withComponentInputBinding()),
    provideHttpClient(),
    // Blocks the very first router navigation on one GET /api/invoices
    // call, so invoicesSig is guaranteed populated (or definitively
    // failed-and-empty) before any route or guard ever runs, covering all
    // 4 feature routes without duplicating loading logic into each one.
    provideAppInitializer(() => {
      const store = inject(InvoiceStore);
      return firstValueFrom(store.loadInvoices());
    })
  ]
};
