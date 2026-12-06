import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { Subscription } from 'rxjs';
import {
  Client,
  ContractDataOut,
  ContractStatisticsDataOut,
  ContractStatus,
  GuidDictionaryItem,
  PageInfo,
  QueryContractDataIn
} from '../../api/api-reference';

const PAGE_SIZES = [10, 25, 50];
const SEARCH_DELAY_MS = 2000;
// Same as FileRules.MaxFileSizeBytes on the backend
const MAX_FILE_SIZE_BYTES = 50 * 1024 * 1024;
// Same as ContractCurrency.All on the backend
const CURRENCIES = ['EUR', 'RSD'];

const STATUS_LABELS: Record<ContractStatus, { label: string; statusClass: string }> = {
  [ContractStatus.Active]: { label: 'Aktivan', statusClass: 'active' },
  [ContractStatus.Expiring]: { label: 'Ističe uskoro', statusClass: 'expiring' },
  [ContractStatus.Expired]: { label: 'Istekao', statusClass: 'expired' },
  [ContractStatus.OpenEnded]: { label: 'Neodređeno', statusClass: 'open-ended' }
};

@Component({
  selector: 'app-contract-list',
  templateUrl: './contract-list.html',
  styleUrl: './contract-list.scss',
  host: { '(document:keydown.escape)': 'closeCreate(); cancelDelete()' }
})
export class ContractList {
  private readonly client = inject(Client);

  protected readonly contracts = signal<ContractDataOut[]>([]);
  protected readonly totalCount = signal(0);
  protected readonly statistics = signal<ContractStatisticsDataOut | null>(null);
  protected readonly loadFailed = signal(false);
  protected readonly actionError = signal<string | null>(null);

  protected readonly searchTerm = signal('');
  // The search the shown list was loaded with; searchTerm runs ahead of it while typing
  protected readonly appliedSearch = signal('');
  protected readonly statusFilter = signal<ContractStatus | ''>('');
  protected readonly companyFilter = signal('');
  protected readonly page = signal(1);
  protected readonly pageSizes = PAGE_SIZES;
  protected readonly pageSize = signal(PAGE_SIZES[0]);

  protected readonly statusOptions = Object.values(ContractStatus).map((value) => ({
    value,
    label: STATUS_LABELS[value].label
  }));

  protected readonly totalPages = computed(() => Math.max(1, Math.ceil(this.totalCount() / this.pageSize())));

  // Delete modal
  protected readonly contractToDelete = signal<ContractDataOut | null>(null);
  protected readonly deleting = signal(false);
  protected readonly deleteError = signal(false);

  // New contract modal
  protected readonly currencies = CURRENCIES;
  protected readonly creating = signal(false);
  protected readonly createOpen = signal(false);
  protected readonly createError = signal<string | null>(null);
  protected readonly companies = signal<GuidDictionaryItem[]>([]);
  protected readonly companyName = signal('');
  protected readonly companyMenuOpen = signal(false);
  protected readonly title = signal('');
  protected readonly signedDate = signal('');
  protected readonly expiryDate = signal('');
  protected readonly value = signal('');
  protected readonly currency = signal(CURRENCIES[0]);
  protected readonly file = signal<File | null>(null);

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
    const dataIn = new QueryContractDataIn({
      pageInfo: new PageInfo({ page: this.page(), pageSize: this.pageSize() }),
      search: search || undefined,
      status: this.statusFilter() || undefined,
      companyId: this.companyFilter() || undefined
    });

    // A newer request replaces an older one still in flight, so a slow old response can't overwrite it
    this.loadSub?.unsubscribe();
    this.loadSub = this.client.contractQuery(dataIn).subscribe({
      next: (result) => {
        this.contracts.set(result.data ?? []);
        this.totalCount.set(result.count);
        this.appliedSearch.set(search);
        this.loadFailed.set(false);
      },
      error: () => this.loadFailed.set(true)
    });
  }

  private loadStatistics(): void {
    this.client.getContractStatistics().subscribe({
      next: (statistics) => this.statistics.set(statistics),
      error: () => this.statistics.set(null)
    });
  }

  // Used by both the company filter and the new contract modal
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

  protected onStatusFilter(status: ContractStatus | ''): void {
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

  protected status(contract: ContractDataOut) {
    return STATUS_LABELS[contract.status ?? ContractStatus.OpenEnded];
  }

  // Dates come as UTC midnight of the contract's day
  protected formatDate(date: Date | undefined): string {
    if (!date) return '—';
    const dd = String(date.getUTCDate()).padStart(2, '0');
    const mm = String(date.getUTCMonth() + 1).padStart(2, '0');
    return `${dd}.${mm}.${date.getUTCFullYear()}.`;
  }

  protected formatValue(contract: ContractDataOut): string {
    if (contract.value == null) return '—';
    return `${contract.value.toLocaleString('sr-Latn-RS', { minimumFractionDigits: 2, maximumFractionDigits: 2 })} ${contract.currency}`;
  }

  protected download(contract: ContractDataOut): void {
    if (!contract.documentId) return;
    this.client.download(contract.documentId).subscribe({
      next: (response) => {
        const url = URL.createObjectURL(response.data);
        const link = document.createElement('a');
        link.href = url;
        link.download = contract.fileName ?? response.fileName ?? contract.code ?? 'ugovor';
        document.body.appendChild(link);
        link.click();
        link.remove();
        URL.revokeObjectURL(url);
      },
      error: () => this.actionError.set('Fajl nije preuzet. Pokušaj ponovo.')
    });
  }

  protected askDelete(contract: ContractDataOut): void {
    this.deleteError.set(false);
    this.contractToDelete.set(contract);
  }

  protected cancelDelete(): void {
    if (!this.deleting()) this.contractToDelete.set(null);
  }

  protected confirmDelete(): void {
    const contract = this.contractToDelete();
    if (!contract) return;

    this.deleting.set(true);
    this.deleteError.set(false);
    this.client.deleteContract(contract.code!).subscribe({
      next: () => {
        this.deleting.set(false);
        this.contractToDelete.set(null);
        // The last row of a page that is not the first one: show the previous page
        if (this.contracts().length === 1 && this.page() > 1) this.page.update((p) => p - 1);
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
    this.title.set('');
    this.signedDate.set('');
    this.expiryDate.set('');
    this.value.set('');
    this.currency.set(CURRENCIES[0]);
    this.file.set(null);
    this.createError.set(null);
    this.createOpen.set(true);
    this.loadCompanies();
  }

  protected closeCreate(): void {
    if (!this.creating()) this.createOpen.set(false);
  }

  protected pickCompany(name: string): void {
    this.companyName.set(name);
    this.companyMenuOpen.set(false);
  }

  protected onFileSelect(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.file.set(input.files?.[0] ?? null);
    input.value = '';
  }

  protected create(): void {
    const name = this.companyName().trim();
    const title = this.title().trim();
    const file = this.file();
    const value = this.value().trim().replace(',', '.');

    const error = this.createValidationError(name, title, value, file);
    if (error) {
      this.createError.set(error);
      return;
    }

    const company = this.selectedCompany();
    this.creating.set(true);
    this.createError.set(null);
    this.client
      .createContract(
        company?.value,
        company ? undefined : name,
        title,
        toUtcDate(this.signedDate()),
        this.expiryDate() ? toUtcDate(this.expiryDate()) : undefined,
        value ? Number(value) : undefined,
        this.currency(),
        { data: file!, fileName: file!.name }
      )
      .subscribe({
        next: () => {
          this.creating.set(false);
          this.createOpen.set(false);
          this.page.set(1);
          this.load();
          this.loadStatistics();
          this.loadCompanies();
        },
        error: () => {
          this.creating.set(false);
          this.createError.set('Ugovor nije sačuvan. Fajl mora biti dozvoljenog tipa i manji od 50 MB.');
        }
      });
  }

  private createValidationError(name: string, title: string, value: string, file: File | null): string | null {
    if (!name) return 'Izaberi firmu ili upiši naziv nove.';
    if (!title) return 'Upiši naziv ugovora.';
    if (!this.signedDate()) return 'Izaberi datum potpisivanja.';
    if (this.expiryDate() && this.expiryDate() < this.signedDate()) return 'Ugovor ne može da istekne pre nego što je potpisan.';
    if (value && !(Number(value) >= 0)) return 'Vrednost mora biti pozitivan broj.';
    if (!file) return 'Dodaj fajl ugovora.';
    // Checked here because the browser would upload the whole file before showing the server's rejection
    if (file.size > MAX_FILE_SIZE_BYTES) return 'Fajl je prevelik. Najveća dozvoljena veličina je 50 MB.';
    return null;
  }
}

// "2026-01-15" from a date input → 2026-01-15T00:00:00Z, so the day doesn't shift when sent as ISO
function toUtcDate(value: string): Date {
  return new Date(`${value}T00:00:00Z`);
}
