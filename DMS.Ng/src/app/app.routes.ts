import { CanDeactivateFn, Routes } from '@angular/router';

// Asks before leaving a new business transaction, distribution case or bank payment that has no file yet, so it isn't saved
const leaveDraft: CanDeactivateFn<{ canLeave(): boolean | Promise<boolean> }> = (component) => component.canLeave();

function loadPlaceholder() {
  return import('./shared/module-placeholder/module-placeholder').then((m) => m.ModulePlaceholder);
}

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'business-transactions' },
  {
    path: 'business-transactions',
    loadComponent: () =>
      import('./business-transactions/business-transaction-list/business-transaction-list').then(
        (m) => m.BusinessTransactionList
      )
  },
  {
    path: 'business-transactions/novi',
    loadComponent: () =>
      import('./business-transactions/business-transaction-detail/business-transaction-detail').then(
        (m) => m.BusinessTransactionDetail
      ),
    data: { draft: true },
    canDeactivate: [leaveDraft]
  },
  {
    path: 'business-transactions/:code',
    loadComponent: () =>
      import('./business-transactions/business-transaction-detail/business-transaction-detail').then(
        (m) => m.BusinessTransactionDetail
      )
  },
  { path: 'import', loadComponent: loadPlaceholder, data: { name: 'Uvoz' } },
  { path: 'export', loadComponent: loadPlaceholder, data: { name: 'Izvoz' } },
  {
    path: 'contracts',
    loadComponent: () => import('./contracts/contract-list/contract-list').then((m) => m.ContractList)
  },
  {
    path: 'bank',
    loadComponent: () => import('./bank/bank-transaction-list/bank-transaction-list').then((m) => m.BankTransactionList)
  },
  {
    path: 'bank/novi',
    loadComponent: () =>
      import('./business-transactions/business-transaction-detail/business-transaction-detail').then(
        (m) => m.BusinessTransactionDetail
      ),
    data: { kind: 'bank', draft: true },
    canDeactivate: [leaveDraft]
  },
  {
    path: 'bank/:code',
    loadComponent: () =>
      import('./business-transactions/business-transaction-detail/business-transaction-detail').then(
        (m) => m.BusinessTransactionDetail
      ),
    data: { kind: 'bank' }
  },
  {
    path: 'bills-of-exchange',
    loadComponent: () => import('./bills-of-exchange/company-list/company-list').then((m) => m.CompanyList)
  },
  {
    path: 'bills-of-exchange/menice/:menicaId',
    loadComponent: () => import('./bills-of-exchange/menica-detail/menica-detail').then((m) => m.MenicaDetail)
  },
  {
    path: 'bills-of-exchange/:companyId',
    loadComponent: () => import('./bills-of-exchange/company-bills/company-bills').then((m) => m.CompanyBills)
  },
  {
    path: 'forms',
    loadComponent: () => import('./forms/form-list/form-list').then((m) => m.FormList)
  },
  { path: 'warehouse', loadComponent: loadPlaceholder, data: { name: 'Skladište' } },
  {
    path: 'distribucija-foseko',
    loadComponent: () =>
      import('./distribucija-foseko/distribution-case-list/distribution-case-list').then((m) => m.DistributionCaseList)
  },
  {
    path: 'distribucija-foseko/novi',
    loadComponent: () =>
      import('./business-transactions/business-transaction-detail/business-transaction-detail').then(
        (m) => m.BusinessTransactionDetail
      ),
    data: { kind: 'distribution', draft: true },
    canDeactivate: [leaveDraft]
  },
  {
    path: 'distribucija-foseko/:code',
    loadComponent: () =>
      import('./business-transactions/business-transaction-detail/business-transaction-detail').then(
        (m) => m.BusinessTransactionDetail
      ),
    data: { kind: 'distribution' }
  },
  { path: 'archive', loadComponent: loadPlaceholder, data: { name: 'Arhiva' } }
];
