import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { Subscription } from 'rxjs';
import { ApiException, Client, FormTemplateDataOut, SortingType } from '../../api/api-reference';

const PAGE_SIZES = [10, 25, 50];
const SEARCH_DELAY_MS = 2000;
// Same as FileRules.MaxFileSizeBytes on the backend
const MAX_FILE_SIZE_BYTES = 50 * 1024 * 1024;
const FILE_TOO_LARGE = 'Fajl je prevelik. Najveća dozvoljena veličina je 50 MB.';

@Component({
  selector: 'app-form-list',
  host: { '(document:keydown.escape)': 'cancelDelete()' },
  templateUrl: './form-list.html',
  styleUrl: './form-list.scss'
})
export class FormList {
  private readonly client = inject(Client);

  protected readonly forms = signal<FormTemplateDataOut[]>([]);
  protected readonly totalCount = signal(0);
  protected readonly loadFailed = signal(false);
  protected readonly searchTerm = signal('');
  // The search the shown list was loaded with; searchTerm runs ahead of it while typing
  protected readonly appliedSearch = signal('');
  protected readonly page = signal(1);
  protected readonly pageSizes = PAGE_SIZES;
  protected readonly pageSize = signal(PAGE_SIZES[0]);
  protected readonly categoryFilter = signal('');
  protected readonly sorting = signal(SortingType.Descending);
  protected readonly SortingType = SortingType;

  private searchTimer?: ReturnType<typeof setTimeout>;
  private loadSub?: Subscription;

  protected readonly adding = signal(false);
  protected readonly saving = signal(false);
  protected readonly saveError = signal<string | null>(null);
  protected readonly newName = signal('');
  protected readonly newCategory = signal('');
  protected readonly categoryMenuOpen = signal(false);
  protected readonly newFile = signal<File | null>(null);
  protected readonly dragOver = signal(false);

  protected readonly formToDelete = signal<FormTemplateDataOut | null>(null);
  protected readonly deleting = signal(false);
  protected readonly deleteError = signal(false);

  // Same list as FileRules.AllowedExtensions on the backend
  protected readonly acceptedFiles =
    '.pdf,.doc,.docx,.xls,.xlsx,.ppt,.pptx,.odt,.ods,.csv,.txt,.xml,.png,.jpg,.jpeg,.gif,.bmp,.tif,.tiff,.zip,.rar,.7z,.msg,.eml';

  protected readonly categories = signal<string[]>([]);

  protected readonly filteredCategories = computed(() => {
    const term = this.newCategory().trim().toLowerCase();
    return this.categories().filter((c) => c.toLowerCase().includes(term));
  });

  // Typed text that is not an existing category can be added as a new one
  protected readonly newCategoryCandidate = computed(() => {
    const typed = this.newCategory().trim();
    if (!typed || this.categories().some((c) => c.toLowerCase() === typed.toLowerCase())) return null;
    return typed;
  });

  protected readonly totalPages = computed(() => Math.max(1, Math.ceil(this.totalCount() / this.pageSize())));

  constructor() {
    this.load();
    this.loadCategories();
    inject(DestroyRef).onDestroy(() => clearTimeout(this.searchTimer));
  }

  private load(): void {
    const search = this.searchTerm().trim();
    // A newer request replaces an older one still in flight, so a slow old response can't overwrite it
    this.loadSub?.unsubscribe();
    this.loadSub = this.client
      .formsGET(this.page(), this.pageSize(), search || undefined, this.categoryFilter() || undefined, this.sorting())
      .subscribe({
        next: (result) => {
          // The last form on a page was deleted; show the page before it
          if (!result.data?.length && this.page() > 1) {
            this.page.update((p) => p - 1);
            this.load();
            return;
          }
          this.forms.set(result.data ?? []);
          this.totalCount.set(result.count);
          this.appliedSearch.set(search);
          this.loadFailed.set(false);
        },
        error: () => this.loadFailed.set(true)
      });
  }

  protected onSearch(value: string): void {
    this.searchTerm.set(value);
    clearTimeout(this.searchTimer);
    this.searchTimer = setTimeout(() => this.applyFilters(), SEARCH_DELAY_MS);
  }

  protected onCategoryFilter(category: string): void {
    this.categoryFilter.set(category);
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

  protected openAdd(): void {
    this.newName.set('');
    this.newCategory.set('');
    this.newFile.set(null);
    this.saveError.set(null);
    this.adding.set(true);
    this.loadCategories();
  }

  private loadCategories(): void {
    this.client.categories().subscribe({
      next: (categories) => this.categories.set(categories),
      error: () => this.categories.set([])
    });
  }

  protected pickCategory(category: string): void {
    this.newCategory.set(category);
    this.categoryMenuOpen.set(false);
  }

  protected onDrop(event: DragEvent): void {
    event.preventDefault();
    this.dragOver.set(false);
    this.newFile.set(event.dataTransfer?.files[0] ?? null);
  }

  protected onFileSelect(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.newFile.set(input.files?.[0] ?? null);
  }

  protected formatSize(bytes: number): string {
    if (bytes < 1024 * 1024) return `${Math.max(1, Math.round(bytes / 1024))} KB`;
    return `${(bytes / (1024 * 1024)).toFixed(1).replace('.', ',')} MB`;
  }

  protected save(): void {
    const file = this.newFile();
    if (!this.newName().trim() || !this.newCategory().trim() || !file) {
      this.saveError.set('Popuni naziv i kategoriju i izaberi fajl.');
      return;
    }

    // Checked here because the browser would upload the whole file before showing the server's rejection
    if (file.size > MAX_FILE_SIZE_BYTES) {
      this.saveError.set(FILE_TOO_LARGE);
      return;
    }

    this.saving.set(true);
    this.saveError.set(null);
    this.client.formsPOST(this.newName(), this.newCategory(), { data: file, fileName: file.name }).subscribe({
      next: () => {
        this.saving.set(false);
        this.adding.set(false);
        this.load();
        this.loadCategories();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        // 413 comes from nginx or Kestrel before the request reaches the API
        this.saveError.set(
          error instanceof ApiException && error.status === 413
            ? FILE_TOO_LARGE
            :'Obrazac nije sačuvan. Fajl mora biti dozvoljenog tipa i manji od 50 MB.'
        );
      }
    });
  }

  protected remove(form: FormTemplateDataOut): void {
    this.deleteError.set(false);
    this.formToDelete.set(form);
  }

  protected cancelDelete(): void {
    if (!this.deleting()) this.formToDelete.set(null);
  }

  protected confirmDelete(): void {
    const form = this.formToDelete();
    if (!form) return;

    this.deleting.set(true);
    this.deleteError.set(false);
    this.client.formsDELETE(form.code!).subscribe({
      next: () => {
        this.deleting.set(false);
        this.formToDelete.set(null);
        this.load();
      },
      error: () => {
        this.deleting.set(false);
        this.deleteError.set(true);
      }
    });
  }

  protected download(form: FormTemplateDataOut): void {
    this.client.download(form.documentId).subscribe({
      next: (response) => {
        const url = URL.createObjectURL(response.data);
        const link = document.createElement('a');
        link.href = url;
        link.download = form.fileName ?? response.fileName ?? 'obrazac';
        document.body.appendChild(link);
        link.click();
        link.remove();
        URL.revokeObjectURL(url);
      },
      error: () => alert('Fajl nije preuzet. Pokušaj ponovo.')
    });
  }
}
