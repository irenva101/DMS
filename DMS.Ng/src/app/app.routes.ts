import { CanDeactivateFn, Routes } from '@angular/router';
import { authGuard, loginGuard } from './auth/auth.guard';

// Asks before leaving a new business transaction, distribution case, bank payment or bill that has no file yet, so it isn't saved
const leaveDraft: CanDeactivateFn<{ canLeave(): boolean | Promise<boolean> }> = (component) => component.canLeave();

export const routes: Routes = [
  {
    path: 'login',
    canActivate: [loginGuard],
    loadComponent: () => import('./auth/login/login').then((m) => m.Login)
  },
  // Everything else needs a signed-in user
  {
    path: '',
    canActivateChild: [authGuard],
    children: [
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
        loadComponent: () => import('./bills-of-exchange/bill-list/bill-list').then((m) => m.BillList)
      },
      {
        path: 'bills-of-exchange/novi',
        loadComponent: () =>
          import('./business-transactions/business-transaction-detail/business-transaction-detail').then(
            (m) => m.BusinessTransactionDetail
          ),
        data: { kind: 'bill', draft: true },
        canDeactivate: [leaveDraft]
      },
      {
        path: 'bills-of-exchange/:code',
        loadComponent: () =>
          import('./business-transactions/business-transaction-detail/business-transaction-detail').then(
            (m) => m.BusinessTransactionDetail
          ),
        data: { kind: 'bill' }
      },
      {
        path: 'forms',
        loadComponent: () => import('./forms/form-list/form-list').then((m) => m.FormList)
      },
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
      }
    ]
  }
];
