import { apiClient } from '../apiClient';
import type { ApiResponse } from '../types';

export interface ReorderAlertItem {
  productId: string;
  sku: string;
  name: string;
  totalOnHand: number;
  reorderLevel: number;
  deficit: number;
}

export interface StockValuationSummary {
  grandTotalValue: number;
  rows: Array<{ productId: string; sku: string; name: string; warehouseId: string; quantityOnHand: number; unitCost: number; totalValue: number }>;
}

export interface CrmFunnelSummary {
  totalLeads: number;
  convertedLeads: number;
  totalDeals: number;
  pipelineValue: number;
  weightedForecast: number;
  stages: Array<{ stage: string; dealCount: number; totalValue: number; weightedValue: number }>;
}

export interface ProfitAndLossSummary {
  totalIncome: number;
  totalExpense: number;
  netProfit: number;
}

export interface BalanceSheetSummary {
  totalAssets: number;
  totalLiabilities: number;
  totalEquity: number;
}

export interface ArApAgingSummary {
  accountsReceivable: number;
  accountsPayable: number;
  netPosition: number;
}

export interface GlobalSearchHit {
  module: string;
  title: string;
  subtitle: string;
  linkPath: string;
}

export const operationsProService = {
  getReorderAlerts: () => apiClient.get<ApiResponse<ReorderAlertItem[]>>('/inventory/reorder-alerts').then((r) => r.data),
  getStockValuation: () => apiClient.get<ApiResponse<StockValuationSummary>>('/inventory/valuation').then((r) => r.data),
  getCrmFunnel: () => apiClient.get<ApiResponse<CrmFunnelSummary>>('/crm/funnel').then((r) => r.data),
  getProfitAndLoss: () => apiClient.get<ApiResponse<ProfitAndLossSummary>>('/accounting/statements/pnl').then((r) => r.data),
  getBalanceSheet: () => apiClient.get<ApiResponse<BalanceSheetSummary>>('/accounting/statements/balance-sheet').then((r) => r.data),
  getArApAging: () => apiClient.get<ApiResponse<ArApAgingSummary>>('/accounting/aging').then((r) => r.data),
  getExpiringDocuments: (withinDays = 30) =>
    apiClient.get<ApiResponse<Array<{ documentId: string; title: string; fileName: string; expiryDate: string; accessScope: string }>>>(
      `/documents/expiring?withinDays=${withinDays}`
    ).then((r) => r.data),
  globalSearch: (q: string) =>
    apiClient.get<ApiResponse<GlobalSearchHit[]>>(`/shared/search?q=${encodeURIComponent(q)}`).then((r) => r.data),
};