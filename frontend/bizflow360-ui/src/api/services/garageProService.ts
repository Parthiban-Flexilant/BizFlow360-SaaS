import { apiClient } from '../apiClient';
import type { ApiResponse } from '../types';

export interface GarageServicePackageItem {
  id: string;
  code: string;
  name: string;
  category: string;
  description?: string | null;
  defaultLabourAmount: number;
  defaultPartsAmount: number;
  estimatedHours: number;
  isActive: boolean;
}

export interface GarageInspectionItem {
  id: string;
  checkPoint: string;
  rating: string;
  notes?: string | null;
}

export interface GarageVehicleInspection {
  id: string;
  jobCardId: string;
  inspectorName: string;
  odometerKm?: number | null;
  fuelLevel: string;
  overallCondition: string;
  summaryNotes?: string | null;
  inspectedAtUtc: string;
  items: GarageInspectionItem[];
}

export interface GarageEstimateItem {
  id: string;
  estimateNumber: string;
  jobCardId: string;
  estimatedLabour: number;
  estimatedParts: number;
  taxAmount: number;
  totalAmount: number;
  status: string;
  validUntilUtc?: string | null;
  respondedAtUtc?: string | null;
  notes?: string | null;
}

export interface GarageServiceReminder {
  id: string;
  customerId: string;
  vehicleId: string;
  reminderType: string;
  dueDateUtc: string;
  dueOdometerKm?: number | null;
  status: string;
  notes?: string | null;
}

export interface GarageProDashboard {
  openJobs: number;
  inProgressJobs: number;
  waitingForPartsJobs: number;
  completedJobs: number;
  totalRevenue: number;
  pendingEstimates: number;
  dueReminders: number;
  technicianWorkload: Array<{
    technicianName: string;
    openJobs: number;
    completedJobs: number;
    totalBilled: number;
  }>;
}

export const garageProService = {
  getDashboard: () => apiClient.get<ApiResponse<GarageProDashboard>>('/garage/pro/dashboard').then((r) => r.data),
  getPackages: (includeInactive = false) =>
    apiClient.get<ApiResponse<GarageServicePackageItem[]>>(`/garage/pro/packages?includeInactive=${includeInactive}`).then((r) => r.data),
  createPackage: (payload: {
    code: string;
    name: string;
    category: string;
    description?: string;
    defaultLabourAmount: number;
    defaultPartsAmount: number;
    estimatedHours: number;
  }) => apiClient.post<ApiResponse<GarageServicePackageItem>>('/garage/pro/packages', payload).then((r) => r.data),
  setPackageStatus: (id: string, active: boolean) =>
    apiClient.patch<ApiResponse<GarageServicePackageItem>>(`/garage/pro/packages/${id}/status?active=${active}`, {}).then((r) => r.data),
  getInspections: (jobCardId?: string) =>
    apiClient.get<ApiResponse<GarageVehicleInspection[]>>(`/garage/pro/inspections${jobCardId ? `?jobCardId=${jobCardId}` : ''}`).then((r) => r.data),
  createInspection: (payload: {
    jobCardId: string;
    inspectorName: string;
    odometerKm?: number;
    fuelLevel: string;
    overallCondition: string;
    summaryNotes?: string;
    items: Array<{ checkPoint: string; rating: string; notes?: string }>;
  }) => apiClient.post<ApiResponse<GarageVehicleInspection>>('/garage/pro/inspections', payload).then((r) => r.data),
  getEstimates: (jobCardId?: string) =>
    apiClient.get<ApiResponse<GarageEstimateItem[]>>(`/garage/pro/estimates${jobCardId ? `?jobCardId=${jobCardId}` : ''}`).then((r) => r.data),
  createEstimate: (payload: {
    jobCardId: string;
    estimatedLabour: number;
    estimatedParts: number;
    taxAmount: number;
    validUntilUtc?: string;
    notes?: string;
  }) => apiClient.post<ApiResponse<GarageEstimateItem>>('/garage/pro/estimates', payload).then((r) => r.data),
  updateEstimateStatus: (id: string, status: string) =>
    apiClient.patch<ApiResponse<GarageEstimateItem>>(`/garage/pro/estimates/${id}/status?status=${encodeURIComponent(status)}`, {}).then((r) => r.data),
  getReminders: (status?: string) =>
    apiClient.get<ApiResponse<GarageServiceReminder[]>>(`/garage/pro/reminders${status ? `?status=${encodeURIComponent(status)}` : ''}`).then((r) => r.data),
  createReminder: (payload: {
    customerId: string;
    vehicleId: string;
    reminderType: string;
    dueDateUtc: string;
    dueOdometerKm?: number;
    notes?: string;
  }) => apiClient.post<ApiResponse<GarageServiceReminder>>('/garage/pro/reminders', payload).then((r) => r.data),
  updateReminderStatus: (id: string, status: string) =>
    apiClient.patch<ApiResponse<GarageServiceReminder>>(`/garage/pro/reminders/${id}/status?status=${encodeURIComponent(status)}`, {}).then((r) => r.data),
};