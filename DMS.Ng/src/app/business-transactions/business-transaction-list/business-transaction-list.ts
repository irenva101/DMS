import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Subscription } from 'rxjs';
import {
  ProcessDataOut,
  ProcessStatisticsDataOut,
  ProcessStatus,
  Client,
  GuidDictionaryItem,
  PageInfo,
  QueryProcessDataIn
} from '../../api/api-reference';
import { StatusDot } from '../status-dot/status-dot';
import { statusFlag, toStepStatus } from '../business-transaction.model';

const PAGE_SIZES = [10, 25, 50];
const SEARCH_DELAY_MS = 2000;

@Component({
  selector: 'app-business-transaction-list',
  imports: [RouterLink, StatusDot],
  templateUrl: './business-transaction-list.html',
  styleUrl: './business-transaction-list.scss',
  host: { '(document:keydown.escape)': 'closeCreate(); cancelDelete()' }
})
export class BusinessTransactionList {
  private readonly client = inject(Client);
  private readonly router = inject(Router);

  protected readonly transactions = signal<ProcessDataOut[]>([]);
  protected readonly totalCount = signal(0);
  protected readonly statistics = signal<ProcessStatisticsDataOut | null>(null);
  protected readonly loadFailed = signal(false);

  protected readonly searchTerm = signal('');
  // The search the shown list was loaded with; searchTerm runs ahead of it while typing
  protected readonly appliedSearch = signal('');
  protected readonly statusFilter = signal<ProcessStatus | ''>('');
  protected readonly companyFilter = signal('');
  protected readonly page = signal(1);
  protected readonly pageSizes = PAGE_SIZES;
  protected readonly pageSize = signal(PAGE_SIZES[0]);

  protected readonly statusOptions = [
    { value: ProcessStatus.MissingDocuments, label: 'Nedostaju dokumenti' },
    { value: ProcessStatus.PendingVerification, label: 'Čeka verifikaciju' },
    { value: ProcessStatus.AwaitingCompletion, label: 'Čeka završnu potvrdu' },
    { value: ProcessStatus.Completed, label: 'Završeno' }
  ];

  protected readonly totalPages = computed(() => Math.max(1, Math.ceil(this.totalCount() / this.pageSize())));

  protected readonly statusFlag = statusFlag;
  protected readonly toStepStatus = toStepStatus;

  // Delete modal
  protected readonly transactionToDelete = signal<ProcessDataOut | null>(null);
  protected readonly deleting = signal(false);
  protected readonly deleteError = signal(false);
  protected readonly ProcessStatus = ProcessStatus;

  // New transaction modal
  protected readonly createOpen = signal(false);
  protected readonly createError = signal<string | null>(null);
  protected readonly companies = signal<GuidDictionaryItem[]>([]);
  protected readonly companyName = signal('');
  protected readonly companyMenuOpen = signal(false);

  protected readonly filteredCompanies = computed(() => {
    const term = this.companyName().trim().toLowerCase();
    return this.companies().filter((c) => (c.name ?? '').toLowerCase().includes(term));
  });

  private readonly selectedCompany = computed(() => {
    const typed = this.companyName().trim().toLowerCase();
    return this.companies().find((c) => (c.name ?? '').toLowerCase() === typed) ?? null;
  });

  // Typed text that is not an existing company is created as a new one
  protected readonly newCompanyCandidate = computed(() => {
    const typed = this.companyName().trim();
    return typed && !this.selectedCompany() ? typed : null;
  });

  private searchTimer?: ReturnType<typeof setTimeout>;
  private loadSub?: Subscription;

  constructor() {
    this.load();
    this.loadStatistics();
    this.loadCompanies();
    inject(DestroyRef).onDestroy(() => clearTimeout(this.searchTimer));
  }

  private load(): void {
    const search = this.searchTerm().trim();
    const dataIn = new QueryProcessDataIn({
      pageInfo: new PageInfo({ page: this.page(), pageSize: this.pageSize() }),
      search: search || undefined,
      status: this.statusFilter() || undefined,
      companyId: this.companyFilter() || undefined
    });

    // A newer request replaces an older one still in flight, so a slow old response can't overwrite it
    this.loadSub?.unsubscribe();
    this.loadSub = this.client.businessTransactionQuery(dataIn).subscribe({
      next: (result) => {
        this.transactions.set(result.data ?? []);
        this.totalCount.set(result.count);
        this.appliedSearch.set(search);
        this.loadFailed.set(false);
      },
      error: () => this.loadFailed.set(true)
    });
  }

  private loadStatistics(): void {
    this.client.getStatistics().subscribe({
      next: (statistics) => this.statistics.set(statistics),
      error: () => this.statistics.set(null)
    });
  }

  protected onSearch(value: string): void {
    this.searchTerm.set(value);
    clearTimeout(this.searchTimer);
    this.searchTimer = setTimeout(() => this.applyFilters(), SEARCH_DELAY_MS);
  }

  protected onStatusFilter(status: ProcessStatus | ''): void {
    this.statusFilter.set(status);
    this.applyFilters();
  }

  protected onCompanyFilter(companyId: string): void {
    this.companyFilter.set(companyId);
    this.applyFilters();
  }

  protected onPageSizeChange(pageSize: number): void {
    this.pageSize.set(pageSize);
    this.applyFilters();
  }

  protected applyFilters(): void {
    clearTimeout(this.searchTimer);
    this.page.set(1);
    this.load();
  }

  protected onPageChange(page: number): void {
    this.page.set(page);
    this.load();
  }

  protected open(transaction: ProcessDataOut): void {
    this.router.navigate(['/business-transactions', transaction.code]);
  }

  protected askDelete(transaction: ProcessDataOut): void {
    this.deleteError.set(false);
    this.transactionToDelete.set(transaction);
  }

  protected cancelDelete(): void {
    if (!this.deleting()) this.transactionToDelete.set(null);
  }

  protected confirmDelete(): void {
    const transaction = this.transactionToDelete();
    if (!transaction) return;

    this.deleting.set(true);
    this.deleteError.set(false);
    this.client.deleteProcess(transaction.code!).subscribe({
      next: () => {
        this.deleting.set(false);
        this.transactionToDelete.set(null);
        // The last row of a page that is not the first one: show the previous page
        if (this.transactions().length === 1 && this.page() > 1) this.page.update((p) => p - 1);
        this.load();
        this.loadStatistics();
      },
      error: () => {
        this.deleting.set(false);
        this.deleteError.set(true);
      }
    });
  }

  protected openCreate(): void {
    this.companyName.set('');
    this.createError.set(null);
    this.createOpen.set(true);
    this.loadCompanies();
  }

  // Used by both the company filter and the new transaction modal
  private loadCompanies(): void {
    this.client.getAllCompaniesForOptions().subscribe({
      next: (companies) => this.companies.set(companies),
      error: () => this.companies.set([])
    });
  }

  protected closeCreate(): void {
    this.createOpen.set(false);
  }

  protected pickCompany(name: string): void {
    this.companyName.set(name);
    this.companyMenuOpen.set(false);
  }

  protected create(): void {
    const name = this.companyName().trim();
    if (!name) {
      this.createError.set('Izaberi klijenta ili upiši naziv novog.');
      return;
    }

    // Nothing is saved yet; the draft page saves the transaction with its first file
    const company = this.selectedCompany();
    this.createOpen.set(false);
    this.router.navigate(['/business-transactions', 'novi'], {
      queryParams: { companyId: company?.value, companyName: company?.name ?? name }
    });
  }
}
