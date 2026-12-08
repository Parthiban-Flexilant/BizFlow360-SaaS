import {
  GarageJobCardItemType,
  GarageJobCardStatus,
  GaragePaymentMethod,
} from '../api/types/garage';
import type { BadgeVariant } from '../components/common/Badge';

export const JOB_CARD_STATUS_META: Record<
  GarageJobCardStatus,
  { label: string; variant: BadgeVariant }
> = {
  [GarageJobCardStatus.Open]: { label: 'Open', variant: 'brand' },
  [GarageJobCardStatus.InProgress]: { label: 'In Progress', variant: 'warning' },
  [GarageJobCardStatus.WaitingForParts]: { label: 'Waiting for Parts', variant: 'neutral' },
  [GarageJobCardStatus.Completed]: { label: 'Completed', variant: 'success' },
  [GarageJobCardStatus.Delivered]: { label: 'Delivered', variant: 'success' },
  [GarageJobCardStatus.Cancelled]: { label: 'Cancelled', variant: 'danger' },
};

export const ALLOWED_STATUS_TRANSITIONS: Record<
  GarageJobCardStatus,
  GarageJobCardStatus[]
> = {
  [GarageJobCardStatus.Open]: [
    GarageJobCardStatus.InProgress,
    GarageJobCardStatus.WaitingForParts,
    GarageJobCardStatus.Completed,
    GarageJobCardStatus.Cancelled,
  ],
  [GarageJobCardStatus.InProgress]: [
    GarageJobCardStatus.WaitingForParts,
    GarageJobCardStatus.Completed,
    GarageJobCardStatus.Cancelled,
  ],
  [GarageJobCardStatus.WaitingForParts]: [
    GarageJobCardStatus.InProgress,
    GarageJobCardStatus.Completed,
    GarageJobCardStatus.Cancelled,
  ],
  [GarageJobCardStatus.Completed]: [
    GarageJobCardStatus.Delivered,
    GarageJobCardStatus.InProgress,
    GarageJobCardStatus.Cancelled,
  ],
  [GarageJobCardStatus.Delivered]: [],
  [GarageJobCardStatus.Cancelled]: [],
};

export const PAYMENT_METHOD_LABELS: Record<GaragePaymentMethod, string> = {
  [GaragePaymentMethod.Cash]: 'Cash',
  [GaragePaymentMethod.UPI]: 'UPI',
  [GaragePaymentMethod.Card]: 'Card',
  [GaragePaymentMethod.BankTransfer]: 'Bank Transfer',
};

export const ITEM_TYPE_LABELS: Record<GarageJobCardItemType, string> = {
  [GarageJobCardItemType.Labour]: 'Labour',
  [GarageJobCardItemType.Part]: 'Spare Part',
};

export function formatMoney(amount: number): string {
  return amount.toLocaleString(undefined, {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });
}

export function formatUtcDate(iso: string | null | undefined): string {
  if (!iso) return '—';
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return '—';
  return date.toLocaleString();
}

export function toLocalDateTimeInputValue(iso: string | null | undefined): string {
  if (!iso) return '';
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return '';
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

export function toUtcIsoOrNull(localDateTime: string): string | null {
  const trimmed = localDateTime.trim();
  if (!trimmed) return null;
  const date = new Date(trimmed);
  if (Number.isNaN(date.getTime())) return null;
  return date.toISOString();
}
