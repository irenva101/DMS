import { Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { RouterLink } from '@angular/router';
import { concatMap, from } from 'rxjs';
import {
  ApiException,
  BusinessTransactionDetailsDataOut,
  BusinessTransactionStatus,
  Client,
  StepDetailsDataOut,
  StepDocumentDataOut,
  StepStatus as ApiStepStatus
} from '../../api/api-reference';
import { StatusDot } from '../status-dot/status-dot';
import { StepStatus, statusFlag, toStepStatus } from '../business-transaction.model';
import { ProgressStep, StepProgress } from '../../shared/step-progress/step-progress';

// Same as FileRules.MaxFileSizeBytes on the backend
const MAX_FILE_SIZE_BYTES = 50 * 1024 * 1024;

@Component({
  selector: 'app-business-transaction-detail',
  imports: [RouterLink, StatusDot, StepProgress],
  templateUrl: './business-transaction-detail.html',
  styleUrl: './business-transaction-detail.scss',
  host: { '(document:keydown.escape)': 'closeModals()' }
})
export class BusinessTransactionDetail {
  private readonly client = inject(Client);

  code = input.required<string>();

  protected readonly transaction = signal<BusinessTransactionDetailsDataOut | null>(null);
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
    () => this.transaction()?.status === BusinessTransactionStatus.AwaitingCompletion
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
      untracked(() => {
        this.loadState.set('loading');
        this.load();
      });
    });
  }

  private load(): void {
    this.client.getBusinessTransaction(this.code()).subscribe({
      next: (transaction) => {
        this.transaction.set(transaction);
        this.loadState.set('loaded');
      },
      error: (error: unknown) => {
        this.loadState.set(error instanceof ApiException && error.status === 404 ? 'notFound' : 'failed');
      }
    });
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
    from(files)
      .pipe(concatMap((file) => this.client.uploadStepDocument(step.id, requirementId, { data: file, fileName: file.name })))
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
        ? this.client.completeBusinessTransaction(this.code())
        : this.client.reopenBusinessTransaction(this.code());
    request.subscribe({
      next: () => this.finishModal(),
      error: () =>
        this.finishModal(
          action === 'complete' ? 'Transakcija nije završena. Pokušaj ponovo.' : 'Transakcija nije ponovo otvorena. Pokušaj ponovo.'
        )
    });
  }

  protected closeModals(): void {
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
