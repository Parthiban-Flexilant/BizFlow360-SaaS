export const GarageJobCardStatus = {
  Open: 1,
  InProgress: 2,
  WaitingForParts: 3,
  Completed: 4,
  Delivered: 5,
  Cancelled: 6,
} as const;

export type GarageJobCardStatus =
  (typeof GarageJobCardStatus)[keyof typeof GarageJobCardStatus];

export const GarageJobCardItemType = {
  Labour: 1,
  Part: 2,
} as const;

export type GarageJobCardItemType =
  (typeof GarageJobCardItemType)[keyof typeof GarageJobCardItemType];

export const GaragePaymentMethod = {
  Cash: 1,
  UPI: 2,
  Card: 3,
  BankTransfer: 4,
} as const;

export type GaragePaymentMethod =
  (typeof GaragePaymentMethod)[keyof typeof GaragePaymentMethod];

export interface GaragePagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface GarageBranchDto {
  id: string;
  name: string;
  branchCode: string;
  isMainBranch: boolean;
}

export interface GarageVehicleDto {
  id: string;
  customerId: string;
  registrationNumber: string;
  make: string;
  model: string;
  year: number | null;
  fuelType: string | null;
  createdAtUtc: string;
}

export interface GarageCustomerDto {
  id: string;
  name: string;
  phone: string;
  email: string | null;
  address: string | null;
  notes: string | null;
  createdAtUtc: string;
  vehicles?: GarageVehicleDto[] | null;
}

export interface CreateCustomerRequest {
  name: string;
  phone: string;
  email?: string | null;
  address?: string | null;
  notes?: string | null;
}

export interface UpdateCustomerRequest {
  name: string;
  phone: string;
  email?: string | null;
  address?: string | null;
  notes?: string | null;
}

export interface CreateVehicleRequest {
  customerId: string;
  registrationNumber: string;
  make: string;
  model: string;
  year?: number | null;
  fuelType?: string | null;
}

export interface UpdateVehicleRequest {
  registrationNumber: string;
  make: string;
  model: string;
  year?: number | null;
  fuelType?: string | null;
}

export interface GarageJobCardItemInput {
  itemType: GarageJobCardItemType;
  description: string;
  quantity: number;
  unitPrice: number;
}

export interface GarageJobCardItemDto {
  id: string;
  itemType: GarageJobCardItemType;
  description: string;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
}

export interface GarageJobCardStatusHistoryDto {
  id: string;
  fromStatus: GarageJobCardStatus | null;
  toStatus: GarageJobCardStatus;
  note: string | null;
  changedByUserId: string;
  changedAtUtc: string;
}

export interface GaragePaymentDto {
  id: string;
  amount: number;
  method: GaragePaymentMethod;
  reference: string | null;
  paidAtUtc: string;
  recordedByUserId: string;
}

export interface GarageJobCardSummaryDto {
  id: string;
  branchId: string;
  branchName: string;
  customerId: string;
  customerName: string;
  customerPhone: string;
  vehicleId: string;
  vehicleRegistrationNumber: string;
  vehicleDisplay: string;
  jobNumber: string;
  complaint: string;
  technicianName: string | null;
  expectedDeliveryUtc: string | null;
  status: GarageJobCardStatus;
  labourTotal: number;
  partsTotal: number;
  discountAmount: number;
  taxAmount: number;
  grandTotal: number;
  invoiceNumber: string | null;
  invoicedAtUtc: string | null;
  paidAmount: number;
  balanceAmount: number;
  createdAtUtc: string;
}

export interface GarageJobCardDetailDto extends GarageJobCardSummaryDto {
  diagnosis: string | null;
  items: GarageJobCardItemDto[];
  statusHistory: GarageJobCardStatusHistoryDto[];
  payments: GaragePaymentDto[];
}

export interface CreateJobCardRequest {
  branchId?: string | null;
  customerId: string;
  vehicleId: string;
  complaint: string;
  diagnosis?: string | null;
  technicianName?: string | null;
  expectedDeliveryUtc?: string | null;
  items?: GarageJobCardItemInput[] | null;
}

export interface UpdateJobCardRequest {
  complaint: string;
  diagnosis?: string | null;
  technicianName?: string | null;
  expectedDeliveryUtc?: string | null;
  items: GarageJobCardItemInput[];
}

export interface TransitionJobCardStatusRequest {
  status: GarageJobCardStatus;
  note?: string | null;
}

export interface GenerateInvoiceRequest {
  discountAmount: number;
  taxAmount: number;
}

export interface RecordPaymentRequest {
  amount: number;
  method: GaragePaymentMethod;
  reference?: string | null;
}
