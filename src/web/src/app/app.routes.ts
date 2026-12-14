import { Routes } from '@angular/router';

import { invoiceExistsGuard } from './core/guards/invoice-exists.guard';

// Summary:
// URL → page map. Pages are lazy-loaded (loadComponent), so each page's code
// is only downloaded the first time it's visited.
// ''             → redirect to /dashboard (bare address)
// /dashboard     → DashboardComponent
// /invoices      → InvoiceGridComponent
// /invoices/:id  → InvoiceDetailComponent, guarded by invoiceExistsGuard:
//                  unknown ID → redirect to /invoices (relies on the invoices
//                  already being loaded by app.config.ts's initializer)
// /upload        → UploadComponent
// '**'           → anything else → /dashboard. Must stay last: routes match top-down.

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
  {
    path: 'dashboard',
    loadComponent: () => import('./features/dashboard/dashboard.component').then((m) => m.DashboardComponent),
  },
  {
    path: 'invoices',
    loadComponent: () => import('./features/invoice-grid/invoice-grid.component').then((m) => m.InvoiceGridComponent),
  },
  {
    path: 'invoices/:id',
    canActivate: [invoiceExistsGuard],
    loadComponent: () =>
      import('./features/invoice-detail/invoice-detail.component').then((m) => m.InvoiceDetailComponent),
  },
  {
    path: 'upload',
    loadComponent: () => import('./features/upload/upload.component').then((m) => m.UploadComponent),
  },
  { path: '**', redirectTo: 'dashboard' },
];
