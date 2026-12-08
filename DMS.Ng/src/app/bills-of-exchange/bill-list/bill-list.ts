import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Subscription } from 'rxjs';
import { BillDataOut, Client, GuidDictionaryItem, PageInfo, QueryBillDataIn, SortingType } from '../../api/api-reference';
import { StatusDot } from '../../business-transactions/status-dot/status-dot';
import { statusFlag, toStepStatus } from '../../business-transactions/business-transaction.model';
import { MATURITY_LABELS, formatBillAmount, formatBillDate } from '../bill-maturity';

const PAGE_SIZES = [10, 25, 50];
const SEARCH_DELAY_MS = 2000;
// Same as ContractCurrency.All on the backend, which bills use too
const CURRENCIES = ['EUR', 'RSD'];

@Component({
  selector: 'app-bill-list',
  imports: [RouterLink, StatusDot],
  templateUrl: './bill-list.html',
  styleUrl: './bill-list.scss',
  host: { '(document:keydown.escape)': 'closeCreate()' }
})
export class BillList {
  private readonly client = inject(Client);
  private readonly router = inject(Router);

  protected readonly bills = signal<BillDataOut[]>([]);
  protected readonly totalCount = signal(0);
  protected readonly loadFailed = signal(false);
  protected readonly companies = signal<GuidDictionaryItem[]>([]);

  protected readonly searchTerm = signal('');
  // The search the shown list was loaded with; searchTerm runs ahead of it while typing
  protected readonly appliedSearch = signal('');
  protected readonly companyFilter = signal('');
  protected readonly sorting = signal(SortingType.Descending);
  protected readonly SortingType = SortingType;
  protected readonly page = signal(1);
  protected readonly pageSizes = PAGE_SIZES;
  protected readonly pageSize = signal(PAGE_SIZES[0]);

  protected readonly totalPages = computed(() => Math.max(1, Math.ceil(this.totalCount() / this.pageSize())));

  protected readonly statusFlag = statusFlag;
  protected readonly toStepStatus = toStepStatus;
  protected readonly maturityLabels = MATURITY_LABELS;
  protected readonly formatDate = formatBillDate;

  // New bill modal
  protected readonly currencies = CURRENCIES;
  protected readonly createOpen = signal(false);
  protected readonly createError = signal<string | null>(null);
  protected readonly companyName = signal('');
  protected readonly companyMenuOpen = signal(false);
  protected readonly amount = signal('');
  protected readonly currency = signal(CURRENCIES[0]);
  protected readonly issueDate = signal('');
  protected readonly maturityDate = signal('');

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
    this.loadCompanies();
    inject(DestroyRef).onDestroy(() => clearTimeout(this.searchTimer));
  }

  private load(): void {
    const search = this.searchTerm().trim();
    const dataIn = new QueryBillDataIn({
      pageInfo: new PageInfo({ page: this.page(), pageSize: this.pageSize() }),
      search: search || undefined,
      companyId: this.companyFilter() || undefined,
      sorting: this.sorting()
    });

    // A newer request replaces an older one still in flight, so a slow old response can't overwrite it
    this.loadSub?.unsubscribe();
    this.loadSub = this.client.billQuery(dataIn).subscribe({
      next: (result) => {
        this.bills.set(result.data ?? []);
        this.totalCount.set(result.count);
        this.appliedSearch.set(search);
        this.loadFailed.set(false);
      },
      error: () => this.loadFailed.set(true)
    });
  }

  // Used by both the company filter and the new bill modal
  private loadCompanies(): void {
    this.client.getAllCompaniesForOptions().subscribe({
      next: (companies) => this.companies.set(companies),
      error: () => this.companies.set([])
    });
  }

  protected onSearch(value: string): void {
    this.searchTerm.set(value);
    clearTimeout(this.searchTimer);
    this.searchTimer = setTimeout(() => this.applyFilters(), SEARCH_DELAY_MS);
  }

  protected onCompanyFilter(companyId: string): void {
    this.companyFilter.set(companyId);
    this.applyFilters();
  }

  protected onSortingChange(sorting: SortingType): void {
    this.sorting.set(sorting);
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

  protected open(bill: BillDataOut): void {
    this.router.navigate(['/bills-of-exchange', bill.code]);
  }

  protected openCreate(): void {
    this.companyName.set('');
    this.amount.set('');
    this.currency.set(CURRENCIES[0]);
    this.issueDate.set('');
    this.maturityDate.set('');
    this.createError.set(null);
    this.createOpen.set(true);
    this.loadCompanies();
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
    const amount = this.amount().trim().replace(',', '.');

    const error = this.createValidationError(name, amount);
    if (error) {
      this.createError.set(error);
      return;
    }

    // Nothing is saved yet; the draft page saves the bill with its first file
    const company = this.selectedCompany();
    this.createOpen.set(false);
    this.router.navigate(['/bills-of-exchange', 'novi'], {
      queryParams: {
        companyId: company?.value,
        companyName: company?.name ?? name,
        amount,
        currency: this.currency(),
        issueDate: this.issueDate(),
        maturityDate: this.maturityDate()
      }
    });
  }

  private createValidationError(name: string, amount: string): string | null {
    if (!name) return 'Izaberi firmu ili upiši naziv nove.';
    if (!(Number(amount) > 0)) return 'Iznos mora biti pozitivan broj.';
    if (!this.issueDate()) return 'Izaberi datum izdavanja.';
    if (!this.maturityDate()) return 'Izaberi datum dospeća.';
    if (this.maturityDate() < this.issueDate()) return 'Menica ne može da dospe pre nego što je izdata.';
    return null;
  }

  protected formatDateTime(date: Date | undefined): string {
    if (!date) return '—';
    const dd = String(date.getDate()).padStart(2, '0');
    const mm = String(date.getMonth() + 1).padStart(2, '0');
    const hh = String(date.getHours()).padStart(2, '0');
    const min = String(date.getMinutes()).padStart(2, '0');
    return `${dd}.${mm}.${date.getFullYear()}. ${hh}:${min}`;
  }

  protected formatAmount(bill: BillDataOut): string {
    return formatBillAmount(bill.amount, bill.currency);
  }
}
