import { describe, it, expect, beforeEach, vi } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { ThemeProvider } from '../context/ThemeContext';
import { ToastProvider } from '../context/ToastContext';
import { AuthProvider } from '../context/AuthContext';
import { coreSaasService } from '../api/services/coreSaasService';
import { operationsService } from '../api/services/operationsService';
import { operationsProService } from '../api/services/operationsProService';
import { InventoryPage } from '../pages/InventoryPage';
import { AccountingPage } from '../pages/AccountingPage';
import { ReportsPage } from '../pages/ReportsPage';
import { OperationsProHubPage } from '../pages/OperationsProHubPage';

const renderWithProviders = (ui: React.ReactElement) =>
  render(
    <ThemeProvider>
      <ToastProvider>
        <AuthProvider>
          <MemoryRouter>{ui}</MemoryRouter>
        </AuthProvider>
      </ToastProvider>
    </ThemeProvider>
  );

describe('Operations Suite Pages (Inventory, Accounting, Reports)', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it('InventoryPage renders products and stock ledger from API', async () => {
    vi.spyOn(operationsService, 'getProducts').mockResolvedValue({
      success: true,
      data: [{ id: 'p1', sku: 'OIL-1', name: 'Engine Oil', costPrice: 20, sellingPrice: 35, taxRate: 18, reorderLevel: 5, status: true }],
      message: 'OK',
      errors: null,
    });
    vi.spyOn(operationsService, 'getWarehouses').mockResolvedValue({ success: true, data: [], message: 'OK', errors: null });
    vi.spyOn(coreSaasService, 'getBranches').mockResolvedValue({ success: true, data: [], message: 'OK', errors: null });
    vi.spyOn(operationsService, 'getStock').mockResolvedValue({ success: true, data: [{ warehouseId: 'w1', productId: 'p1', quantityOnHand: 12, reservedQuantity: 0 }], message: 'OK', errors: null });
    vi.spyOn(operationsService, 'getLedger').mockResolvedValue({ success: true, data: [], message: 'OK', errors: null });

    renderWithProviders(<InventoryPage />);
    await waitFor(() => expect(screen.getByText('Engine Oil')).toBeInTheDocument());
    expect(screen.getByText('In Stock')).toBeInTheDocument();
  });

  it('AccountingPage renders trial balance and financial summary', async () => {
    vi.spyOn(operationsService, 'getAccounts').mockResolvedValue({ success: true, data: [], message: 'OK', errors: null });
    vi.spyOn(operationsService, 'getJournals').mockResolvedValue({ success: true, data: [], message: 'OK', errors: null });
    vi.spyOn(operationsService, 'getTrialBalance').mockResolvedValue({
      success: true,
      data: [{ accountId: 'a1', code: '1000', name: 'Cash on Hand', accountType: 'Asset', debitBalance: 500, creditBalance: 0 }],
      message: 'OK',
      errors: null,
    });
    vi.spyOn(operationsService, 'getFinancialSummary').mockResolvedValue({
      success: true,
      data: { totalAssets: 500, totalLiabilities: 0, totalEquity: 0, totalIncome: 500, totalExpense: 0, netProfit: 500 },
      message: 'OK',
      errors: null,
    });

    renderWithProviders(<AccountingPage />);
    await waitFor(() => expect(screen.getByText('Cash on Hand')).toBeInTheDocument());
    expect(screen.getByText('Trial Balance')).toBeInTheDocument();
  });

  it('ReportsPage renders real executive KPIs from backend', async () => {
    vi.spyOn(operationsService, 'getExecutiveSummary').mockResolvedValue({
      success: true,
      data: {
        activeBranches: 2,
        activeMembers: 5,
        activeProducts: 18,
        totalSalesAmount: 12450,
        totalPurchaseBills: 4200,
        openCrmLeads: 7,
        upcomingAppointments: 3,
        activeEmployees: 6,
        activeProjects: 2,
        storedDocuments: 9,
        garageJobCards: 14,
        tuitionStudents: 35,
      },
      message: 'OK',
      errors: null,
    });

    renderWithProviders(<ReportsPage />);
    await waitFor(() => expect(screen.getByText('12450.00')).toBeInTheDocument());
    expect(screen.getByText('Tuition Students')).toBeInTheDocument();
    expect(screen.getByText('35')).toBeInTheDocument();
  });

  it('OperationsProHubPage renders valuation, funnel, financial statements, and search', async () => {
    vi.spyOn(operationsProService, 'getReorderAlerts').mockResolvedValue({ success: true, data: [], message: 'OK', errors: null });
    vi.spyOn(operationsProService, 'getStockValuation').mockResolvedValue({ success: true, data: { grandTotalValue: 4500, rows: [] }, message: 'OK', errors: null });
    vi.spyOn(operationsProService, 'getCrmFunnel').mockResolvedValue({ success: true, data: { totalLeads: 4, convertedLeads: 1, totalDeals: 2, pipelineValue: 15000, weightedForecast: 9000, stages: [] }, message: 'OK', errors: null });
    vi.spyOn(operationsProService, 'getProfitAndLoss').mockResolvedValue({ success: true, data: { totalIncome: 5000, totalExpense: 2000, netProfit: 3000 }, message: 'OK', errors: null });
    vi.spyOn(operationsProService, 'getBalanceSheet').mockResolvedValue({ success: true, data: { totalAssets: 8000, totalLiabilities: 1000, totalEquity: 7000 }, message: 'OK', errors: null });
    vi.spyOn(operationsProService, 'getArApAging').mockResolvedValue({ success: true, data: { accountsReceivable: 2000, accountsPayable: 500, netPosition: 1500 }, message: 'OK', errors: null });
    vi.spyOn(operationsProService, 'getExpiringDocuments').mockResolvedValue({ success: true, data: [], message: 'OK', errors: null });

    renderWithProviders(<OperationsProHubPage />);
    await waitFor(() => expect(screen.getByText(/4500\.00/)).toBeInTheDocument());
    expect(screen.getByText(/9000\.00/)).toBeInTheDocument();
    expect(screen.getByText('3000.00')).toBeInTheDocument();
  });
});
