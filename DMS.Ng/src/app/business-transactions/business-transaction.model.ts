import { BusinessTransactionStatus, StepStatus as ApiStepStatus } from '../api/api-reference';

// Also drives StatusDot and StepProgress in other modules
export type StepStatus = 'verified' | 'pending' | 'missing';

export function toStepStatus(status: ApiStepStatus | undefined): StepStatus {
  if (status === ApiStepStatus.Verified) return 'verified';
  if (status === ApiStepStatus.Submitted) return 'pending';
  return 'missing';
}

export interface StatusFlag {
  statusClass: 'missing' | 'pending' | 'done';
  label: string;
}

export function statusFlag(status: BusinessTransactionStatus | undefined, missingDocuments: number): StatusFlag {
  switch (status) {
    case BusinessTransactionStatus.Completed:
      return { statusClass: 'done', label: 'završeno' };
    case BusinessTransactionStatus.AwaitingCompletion:
      return { statusClass: 'pending', label: 'čeka završnu potvrdu' };
    case BusinessTransactionStatus.PendingVerification:
      return { statusClass: 'pending', label: 'čeka verifikaciju' };
    default:
      return { statusClass: 'missing', label: missingLabel(missingDocuments) };
  }
}

// 1 dokument, 2-4 dokumenta, 5+ dokumenata
function missingLabel(count: number): string {
  const lastTwo = count % 100;
  const last = count % 10;
  if (last === 1 && lastTwo !== 11) return `${count} dokument nedostaje`;
  if (last >= 2 && last <= 4 && (lastTwo < 12 || lastTwo > 14)) return `${count} dokumenta nedostaju`;
  return `${count} dokumenata nedostaje`;
}
