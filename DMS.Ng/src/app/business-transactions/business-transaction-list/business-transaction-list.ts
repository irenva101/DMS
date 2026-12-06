import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Subscription } from 'rxjs';
import {
  BusinessTransactionDataOut,
  BusinessTransactionStatisticsDataOut,
  BusinessTransactionStatus,
  Client,
  CreateBusinessTransactionDataIn,
  GuidDictionaryItem,
  PageInfo,
  QueryBusinessTransactionDataIn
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
  host: { '(document:keydown.escape)': 'closeCreate()' }
})
export class BusinessTransactionList {
  private readonly client = inject(Client);
  private readonly router = inject(Router);

  protected readonly transactions = signal<BusinessTransactionDataOut[]>([]);
  protected readonly totalCount = signal(0);
  protected readonly statistics = signal<BusinessTransactionStatisticsDataOut | null>(null);
  protected readonly loadFailed = signal(false);

  protected readonly searchTerm = signal('');
  // The search the shown list was loaded with; searchTerm runs ahead of it while typing
  protected readonly appliedSearch = signal('');
  protected readonly statusFilter = signal<BusinessTransactionStatus | ''>('');
  protected readonly companyFilter = signal('');
  protected readonly page = signal(1);
  protected readonly pageSizes = PAGE_SIZES;
  protected readonly pageSize = signal(PAGE_SIZES[0]);

  protected readonly statusOptions = [
    { value: BusinessTransactionStatus.MissingDocuments, label: 'Nedostaju dokumenti' },
    { value: BusinessTransactionStatus.PendingVerification, label: 'Čeka verifikaciju' },
    { value: BusinessTransactionStatus.AwaitingCompletion, label: 'Čeka završnu potvrdu' },
    { value: BusinessTransactionStatus.Completed, label: 'Završeno' }
  ];

  protected readonly totalPages = computed(() => Math.max(1, Math.ceil(this.totalCount() / this.pageSize())));

  protected readonly statusFlag = statusFlag;
  protected readonly toStepStatus = toStepStatus;

  // New transaction modal
  protected readonly creating = signal(false);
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
    const dataIn = new QueryBusinessTransactionDataIn({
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

  protected onStatusFilter(status: BusinessTransactionStatus | ''): void {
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

  protected open(transaction: BusinessTransactionDataOut): void {
    this.router.navigate(['/business-transactions', transaction.code]);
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
    if (!this.creating()) this.createOpen.set(false);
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

    const company = this.selectedCompany();
    this.creating.set(true);
    this.createError.set(null);
    this.client
      .createBusinessTransaction(
        new CreateBusinessTransactionDataIn({ companyId: company?.value, companyName: company ? undefined : name })
      )
      .subscribe({
        next: (code) => {
          this.creating.set(false);
          this.createOpen.set(false);
          this.router.navigate(['/business-transactions', code]);
        },
        error: () => {
          this.creating.set(false);
          this.createError.set('Transakcija nije napravljena. Pokušaj ponovo.');
        }
      });
  }
}
