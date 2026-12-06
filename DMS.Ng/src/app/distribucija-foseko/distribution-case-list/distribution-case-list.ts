import { Component, DestroyRef, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Subscription } from 'rxjs';
import {
  Client,
  CustomerType,
  GuidDictionaryItem,
  PageInfo,
  ProcessDataOut,
  ProcessStatisticsDataOut,
  ProcessStatus,
  QueryProcessByCustomerTypeDataIn
} from '../../api/api-reference';
import { StatusDot } from '../../business-transactions/status-dot/status-dot';
import { statusFlag, toStepStatus } from '../../business-transactions/business-transaction.model';

const PAGE_SIZES = [10, 25, 50];
const SEARCH_DELAY_MS = 2000;
// ?tip=inostrani in the URL, so coming back from a case opens the same tab
const FOREIGN_TAB = 'inostrani';

@Component({
  selector: 'app-distribution-case-list',
  imports: [RouterLink, StatusDot],
  templateUrl: './distribution-case-list.html',
  styleUrl: './distribution-case-list.scss',
  host: { '(document:keydown.escape)': 'closeCreate(); cancelDelete()' }
})
export class DistributionCaseList {
  private readonly client = inject(Client);
  private readonly router = inject(Router);

  // Query param
  tip = input<string>();

  protected readonly customerType = computed(() =>
    this.tip() === FOREIGN_TAB ? CustomerType.Foreign : CustomerType.Domestic
  );
  protected readonly isForeign = computed(() => this.customerType() === CustomerType.Foreign);
  protected readonly CustomerType = CustomerType;

  protected readonly cases = signal<ProcessDataOut[]>([]);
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
  protected readonly caseToDelete = signal<ProcessDataOut | null>(null);
  protected readonly deleting = signal(false);
  protected readonly deleteError = signal(false);
  protected readonly ProcessStatus = ProcessStatus;

  // New case modal
  protected readonly createOpen = signal(false);
  protected readonly createError = signal<string | null>(null);
  protected readonly companies = signal<GuidDictionaryItem[]>([]);
  protected readonly companyName = signal('');
  protected readonly companyMenuOpen = signal(false);
  protected readonly countryCode = signal('');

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

  // Only a new foreign customer needs a country; domestic ones are always RS
  protected readonly needsCountry = computed(() => this.isForeign() && !!this.newCompanyCandidate());

  private searchTimer?: ReturnType<typeof setTimeout>;
  private loadSub?: Subscription;

  constructor() {
    // Each tab starts with clean filters
    effect(() => {
      this.customerType();
      untracked(() => {
        clearTimeout(this.searchTimer);
        this.searchTerm.set('');
        this.statusFilter.set('');
        this.companyFilter.set('');
        this.page.set(1);
        this.cases.set([]);
        this.totalCount.set(0);
        this.statistics.set(null);
        this.load();
        this.loadStatistics();
      });
    });
    this.loadCompanies();
    inject(DestroyRef).onDestroy(() => clearTimeout(this.searchTimer));
  }

  protected selectTab(customerType: CustomerType): void {
    this.router.navigate([], {
      queryParams: { tip: customerType === CustomerType.Foreign ? FOREIGN_TAB : null }
    });
  }

  private load(): void {
    const search = this.searchTerm().trim();
    const dataIn = new QueryProcessByCustomerTypeDataIn({
      pageInfo: new PageInfo({ page: this.page(), pageSize: this.pageSize() }),
      search: search || undefined,
      status: this.statusFilter() || undefined,
      companyId: this.companyFilter() || undefined,
      customerType: this.customerType()
    });

    // A newer request replaces an older one still in flight, so a slow old response can't overwrite it
    this.loadSub?.unsubscribe();
    this.loadSub = this.client.distributionQuery(dataIn).subscribe({
      next: (result) => {
        this.cases.set(result.data ?? []);
        this.totalCount.set(result.count);
        this.appliedSearch.set(search);
        this.loadFailed.set(false);
      },
      error: () => this.loadFailed.set(true)
    });
  }

  private loadStatistics(): void {
    const customerType = this.customerType();
    this.client.getDistributionStatistics(customerType).subscribe({
      next: (statistics) => {
        // Ignore an answer for a tab that was left in the meantime
        if (customerType === this.customerType()) this.statistics.set(statistics);
      },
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

  protected open(distributionCase: ProcessDataOut): void {
    this.router.navigate(['/distribucija-foseko', distributionCase.code]);
  }

  protected askDelete(distributionCase: ProcessDataOut): void {
    this.deleteError.set(false);
    this.caseToDelete.set(distributionCase);
  }

  protected cancelDelete(): void {
    if (!this.deleting()) this.caseToDelete.set(null);
  }

  protected confirmDelete(): void {
    const distributionCase = this.caseToDelete();
    if (!distributionCase) return;

    this.deleting.set(true);
    this.deleteError.set(false);
    this.client.deleteProcess(distributionCase.code!).subscribe({
      next: () => {
        this.deleting.set(false);
        this.caseToDelete.set(null);
        // The last row of a page that is not the first one: show the previous page
        if (this.cases().length === 1 && this.page() > 1) this.page.update((p) => p - 1);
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
    this.countryCode.set('');
    this.createError.set(null);
    this.createOpen.set(true);
    this.loadCompanies();
  }

  // Used by both the company filter and the new case modal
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
      this.createError.set('Izaberi kupca ili upiši naziv novog.');
      return;
    }

    const country = this.countryCode().trim().toUpperCase();
    if (this.needsCountry() && !/^[A-Z]{2}$/.test(country)) {
      this.createError.set('Upiši dvoslovnu oznaku zemlje novog kupca, npr. DE.');
      return;
    }
    if (this.needsCountry() && country === 'RS') {
      this.createError.set('Inostrani kupac ne može biti iz Srbije. Za njega otvori tab „Domaći kupci“.');
      return;
    }

    // Nothing is saved yet; the draft page saves the case with its first file
    const company = this.selectedCompany();
    this.createOpen.set(false);
    this.router.navigate(['/distribucija-foseko', 'novi'], {
      queryParams: {
        tip: this.isForeign() ? FOREIGN_TAB : undefined,
        companyId: company?.value,
        companyName: company?.name ?? name,
        countryCode: this.needsCountry() ? country : undefined
      }
    });
  }
}
