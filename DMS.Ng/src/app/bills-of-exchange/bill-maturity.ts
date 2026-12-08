import { BillMaturityStatus } from '../api/api-reference';

// Labels and pill classes of the maturity status; used by the bill list and the bill's page
export const MATURITY_LABELS: Record<BillMaturityStatus, { label: string; statusClass: string }> = {
  [BillMaturityStatus.Active]: { label: 'Aktivna', statusClass: 'done' },
  [BillMaturityStatus.DueSoon]: { label: 'Dospeva uskoro', statusClass: 'pending' },
  [BillMaturityStatus.Due]: { label: 'Dospela', statusClass: 'missing' }
};

// Dates of a bill come as UTC midnight of its day
export function formatBillDate(date: Date | undefined): string {
  if (!date) return '—';
  const dd = String(date.getUTCDate()).padStart(2, '0');
  const mm = String(date.getUTCMonth() + 1).padStart(2, '0');
  return `${dd}.${mm}.${date.getUTCFullYear()}.`;
}

export function formatBillAmount(amount: number, currency: string | undefined): string {
  return `${amount.toLocaleString('sr-Latn-RS', { minimumFractionDigits: 2, maximumFractionDigits: 2 })} ${currency ?? ''}`;
}
