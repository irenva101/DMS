import { Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Observable, concatMap, from, map, switchMap } from 'rxjs';
import {
  ApiException,
  ProcessDetailsDataOut,
  ProcessStatus,
  Client,
  CustomerType,
  FileParameter,
  StepDetailsDataOut,
  StepDocumentDataOut,
  StepStatus as ApiStepStatus
} from '../../api/api-reference';
import { StatusDot } from '../status-dot/status-dot';
import { StepStatus, statusFlag, toStepStatus } from '../business-transaction.model';
import { ProgressStep, StepProgress } from '../../shared/step-progress/step-progress';

// Same as FileRules.MaxFileSizeBytes on the backend
const MAX_FILE_SIZE_BYTES = 50 * 1024 * 1024;

// The same page shows business transactions and distribution cases; the route says which
const TEXTS = {
  transaction: {
    backLink: '/business-transactions',
    backLabel: 'Sve transakcije',
    notFound: 'Transakcija nije pronađena.',
    loadFailed: 'Transakcija nije učitana. Proveri da li API radi pa osveži stranicu.',
    completeButton: 'Završi transakciju',
    lockedBanner: 'Transakcija je završena i zaključana. Fajlovi se mogu preuzeti, ali ne i menjati.',
    stepsLabel: 'Koraci transakcije',
    completeTitle: 'Završiti transakciju?',
    completeText: 'Svi koraci su verifikovani. Posle završetka transakcija se zaključava: fajlovi se ne mogu dodavati ni brisati dok se ponovo ne otvori.',
    reopenTitle: 'Ponovo otvoriti transakciju?',
    reopenText: 'Transakcija se otključava, pa se fajlovi ponovo mogu dodavati i brisati. Posle izmena treba je ponovo završiti.',
    completeFailed: 'Transakcija nije završena. Pokušaj ponovo.',
    reopenFailed: 'Transakcija nije ponovo otvorena. Pokušaj ponovo.',
    draftHint: 'Nova transakcija: čuva se tek kad dodaš prvi fajl.',
    leaveText: 'Nijedan fajl nije dodat, pa transakcija neće biti sačuvana.'
  },
  distribution: {
    backLink: '/distribucija-foseko',
    backLabel: 'Svi slučajevi',
    notFound: 'Slučaj nije pronađen.',
    loadFailed: 'Slučaj nije učitan. Proveri da li API radi pa osveži stranicu.',
    completeButton: 'Završi slučaj',
    lockedBanner: 'Slučaj je završen i zaključan. Fajlovi se mogu preuzeti, ali ne i menjati.',
    stepsLabel: 'Koraci slučaja',
    completeTitle: 'Završiti slučaj?',
    completeText: 'Svi koraci su verifikovani. Posle završetka slučaj se zaključava: fajlovi se ne mogu dodavati ni brisati dok se ponovo ne otvori.',
    reopenTitle: 'Ponovo otvoriti slučaj?',
    reopenText: 'Slučaj se otključava, pa se fajlovi ponovo mogu dodavati i brisati. Posle izmena treba ga ponovo završiti.',
    completeFailed: 'Slučaj nije završen. Pokušaj ponovo.',
    reopenFailed: 'Slučaj nije ponovo otvoren. Pokušaj ponovo.',
    draftHint: 'Nov slučaj: čuva se tek kad dodaš prvi fajl.',
    leaveText: 'Nijedan fajl nije dodat, pa slučaj neće biti sačuvan.'
  }
};

@Component({
  selector: 'app-business-transaction-detail',
  imports: [RouterLink, StatusDot, StepProgress],
  templateUrl: './business-transaction-detail.html',
  styleUrl: './business-transaction-detail.scss',
  host: {
    '(document:keydown.escape)': 'closeModals()',
    '(window:beforeunload)': 'onBeforeUnload($event)'
  }
})
export class BusinessTransactionDetail {
  private readonly client = inject(Client);
  private readonly router = inject(Router);

  // Empty for a draft
  code = input<string>();
  // From the route data; the router sets undefined when the route has none
  kind = input<keyof typeof TEXTS | undefined>('transaction');
  // A new process that is saved only with its first file; the rest comes from query params
  draft = input<boolean | undefined>(false);
  companyId = input<string>();
  companyName = input<string>();
  countryCode = input<string>();
  tip = input<string>();

  // Set once the draft is saved, or when leaving it needs no confirmation
  private canLeaveDraft = false;
  private leaveResolve?: (leave: boolean) => void;
  protected readonly leaveConfirmOpen = signal(false);

  protected readonly texts = computed(() => TEXTS[this.kind() ?? 'transaction']);
  // A foreign distribution case goes back to the foreign customers tab
  protected readonly backQueryParams = computed(() =>
    (this.draft() ? this.tip() === 'inostrani' : this.code()?.startsWith('DIST-I-')) ? { tip: 'inostrani' } : null
  );

  protected readonly transaction = signal<ProcessDetailsDataOut | null>(null);
  protected readonly loadState = signal<'loading' | 'loaded' | 'notFound' | 'failed'>('loading');
  protected readonly actionError = signal<string | null>(null);
  protected readonly busyStepId = signal<string | null>(null);
  // A requirement id, or "extra-" + step id for extra attachments
  protected readonly dragOverTarget = signal<string | null>(null);

  protected readonly documentToDelete = signal<StepDocumentDataOut | null>(null);
  protected readonly confirmAction = signal<'complete' | 'reopen' | null>(null);
  protected readonly stepToVerify = signal<StepDetailsDataOut | null>(null);
  protected readonly working = signal(false);

  protected readonly toStepStatus = toStepStatus;
  protected readonly ApiStepStatus = ApiStepStatus;

  protected readonly locked = computed(() => this.transaction()?.isCompleted ?? false);
  protected readonly canComplete = computed(
    () => this.transaction()?.status === ProcessStatus.AwaitingCompletion
  );
  protected readonly flag = computed(() => {
    const tx = this.transaction();
    return tx ? statusFlag(tx.status, tx.missingDocuments) : null;
  });
  protected readonly progressSteps = computed<ProgressStep[]>(() =>
    (this.transaction()?.steps ?? []).map((s) => ({ name: s.name ?? '', status: toStepStatus(s.status) }))
  );

  constructor() {
    effect(() => {
      this.code();
      this.draft();
      untracked(() => {
        this.loadState.set('loading');
        if (this.draft()) this.loadDraft();
        else this.load();
      });
    });
  }

  private load(): void {
    this.client.getProcess(this.code()!).subscribe({
      next: (transaction) => {
        this.transaction.set(transaction);
        this.loadState.set('loaded');
      },
      error: (error: unknown) => {
        this.loadState.set(error instanceof ApiException && error.status === 404 ? 'notFound' : 'failed');
      }
    });
  }

  private customerType(): CustomerType {
    return this.tip() === 'inostrani' ? CustomerType.Foreign : CustomerType.Domestic;
  }

  // Shows the template's steps; nothing is saved until the first file
  private loadDraft(): void {
    if (!this.companyId() && !this.companyName()) {
      // Opened without the list's modal
      this.canLeaveDraft = true;
      this.router.navigate([this.texts().backLink], { queryParams: this.backQueryParams(), replaceUrl: true });
      return;
    }

    const request =
      this.kind() === 'distribution'
        ? this.client.getDistributionTemplate(this.customerType())
        : this.client.getBusinessTransactionTemplate();
    request.subscribe({
      next: (steps) => {
        this.transaction.set(
          new ProcessDetailsDataOut({
            // No code until saved
            code: '',
            companyName: this.companyName() ?? '',
            status: ProcessStatus.MissingDocuments,
            // Same rule as ProcessStatusRules.MissingDocuments on the backend
            missingDocuments: steps.reduce(
              (sum, s) => sum + Math.max(1, s.requirements?.filter((r) => r.isRequired).length ?? 0),
              0
            ),
            isCompleted: false,
            steps
          })
        );
        this.loadState.set('loaded');
      },
      error: () => this.loadState.set('failed')
    });
  }

  // The first file saves the draft; other files dropped with it are uploaded right after
  private createWithFiles(step: StepDetailsDataOut, requirementId: string | undefined, files: File[]): void {
    const [first, ...rest] = files;
    const companyName = this.companyId() ? undefined : this.companyName();
    const create: Observable<string> =
      this.kind() === 'distribution'
        ? this.client.createDistribution(
            this.customerType(),
            this.companyId(),
            companyName,
            this.countryCode(),
            step.id,
            requirementId,
            toFileParameter(first)
          )
        : this.client.createBusinessTransaction(
            this.companyId(),
            companyName,
            undefined,
            step.id,
            requirementId,
            toFileParameter(first)
          );

    create.subscribe({
      next: (code) => {
        // Saved from here on, so leaving needs no confirmation
        this.canLeaveDraft = true;
        const openSaved = () => this.router.navigate([this.texts().backLink, code], { replaceUrl: true });
        if (!rest.length) {
          openSaved();
          return;
        }

        // Saved steps have their own ids; the draft's step is found by its order.
        // The saved page opens even if one of these fails, and shows which files are there
        this.client
          .getProcess(code)
          .pipe(
            map((process) => process.steps?.find((s) => s.order === step.order)?.id),
            switchMap((stepId) =>
              from(rest).pipe(concatMap((file) => this.client.uploadStepDocument(stepId, requirementId, toFileParameter(file))))
            )
          )
          .subscribe({ complete: openSaved, error: openSaved });
      },
      error: () => {
        this.busyStepId.set(null);
        this.actionError.set('Fajl nije sačuvan. Mora biti dozvoljenog tipa i manji od 50 MB.');
      }
    });
  }

  // Used by the route's canDeactivate
  canLeave(): boolean | Promise<boolean> {
    if (!this.draft() || this.canLeaveDraft) return true;
    this.leaveConfirmOpen.set(true);
    return new Promise((resolve) => (this.leaveResolve = resolve));
  }

  protected answerLeave(leave: boolean): void {
    this.leaveConfirmOpen.set(false);
    this.leaveResolve?.(leave);
    this.leaveResolve = undefined;
  }

  // Closing the tab or reloading; the browser shows its own message
  protected onBeforeUnload(event: BeforeUnloadEvent): void {
    if (this.draft() && !this.canLeaveDraft) event.preventDefault();
  }

  protected statusLabel(status: StepStatus): string {
    return status === 'verified' ? 'Verifikovano' : status === 'pending' ? 'Priloženo' : 'Nedostaje';
  }

  protected onDragOver(event: DragEvent, target: string): void {
    event.preventDefault();
    if (!this.locked()) this.dragOverTarget.set(target);
  }

  protected onDragLeave(target: string): void {
    if (this.dragOverTarget() === target) this.dragOverTarget.set(null);
  }

  protected onDrop(event: DragEvent, step: StepDetailsDataOut, requirementId?: string): void {
    event.preventDefault();
    this.dragOverTarget.set(null);
    if (event.dataTransfer?.files.length) this.upload(step, requirementId, event.dataTransfer.files);
  }

  protected onFileSelect(event: Event, step: StepDetailsDataOut, requirementId?: string): void {
    const input = event.target as HTMLInputElement;
    if (input.files?.length) this.upload(step, requirementId, input.files);
    input.value = '';
  }

  private upload(step: StepDetailsDataOut, requirementId: string | undefined, fileList: FileList): void {
    if (this.locked() || this.busyStepId()) return;

    const files = Array.from(fileList);
    // Checked here because the browser would upload the whole file before showing the server's rejection
    if (files.some((f) => f.size > MAX_FILE_SIZE_BYTES)) {
      this.actionError.set('Fajl je prevelik. Najveća dozvoljena veličina je 50 MB.');
      return;
    }

    this.actionError.set(null);
    this.busyStepId.set(step.id!);
    if (this.draft()) {
      this.createWithFiles(step, requirementId, files);
      return;
    }
    from(files)
      .pipe(concatMap((file) => this.client.uploadStepDocument(step.id, requirementId, toFileParameter(file))))
      .subscribe({
        complete: () => {
          this.busyStepId.set(null);
          this.load();
        },
        error: () => {
          this.busyStepId.set(null);
          this.actionError.set('Fajl nije sačuvan. Mora biti dozvoljenog tipa i manji od 50 MB.');
          this.load();
        }
      });
  }

  protected confirmVerify(): void {
    const step = this.stepToVerify();
    if (!step) return;

    this.working.set(true);
    this.client.verifyStep(step.id!).subscribe({
      next: () => this.finishModal(),
      error: () => this.finishModal('Korak nije verifikovan. Proveri da li su priloženi svi traženi dokumenti.')
    });
  }

  protected download(document: StepDocumentDataOut): void {
    this.client.download(document.id!).subscribe({
      next: (response) => {
        const url = URL.createObjectURL(response.data);
        const link = window.document.createElement('a');
        link.href = url;
        link.download = document.fileName ?? response.fileName ?? 'dokument';
        window.document.body.appendChild(link);
        link.click();
        link.remove();
        URL.revokeObjectURL(url);
      },
      error: () => this.actionError.set('Fajl nije preuzet. Pokušaj ponovo.')
    });
  }

  protected askDelete(document: StepDocumentDataOut): void {
    if (!this.locked()) this.documentToDelete.set(document);
  }

  protected confirmDelete(): void {
    const document = this.documentToDelete();
    if (!document) return;

    this.working.set(true);
    this.client.deleteStepDocument(document.id!).subscribe({
      next: () => this.finishModal(),
      error: () => this.finishModal('Fajl nije obrisan. Pokušaj ponovo.')
    });
  }

  protected confirmCompleteOrReopen(): void {
    const action = this.confirmAction();
    if (!action) return;

    this.working.set(true);
    const request =
      action === 'complete'
        ? this.client.completeProcess(this.code()!)
        : this.client.reopenProcess(this.code()!);
    request.subscribe({
      next: () => this.finishModal(),
      error: () =>
        this.finishModal(action === 'complete' ? this.texts().completeFailed : this.texts().reopenFailed)
    });
  }

  protected closeModals(): void {
    if (this.leaveConfirmOpen()) this.answerLeave(false);
    if (this.working()) return;
    this.documentToDelete.set(null);
    this.confirmAction.set(null);
    this.stepToVerify.set(null);
  }

  private finishModal(error?: string): void {
    this.working.set(false);
    this.documentToDelete.set(null);
    this.confirmAction.set(null);
    this.stepToVerify.set(null);
    this.actionError.set(error ?? null);
    this.load();
  }
}

function toFileParameter(file: File): FileParameter {
  return { data: file, fileName: file.name };
}
