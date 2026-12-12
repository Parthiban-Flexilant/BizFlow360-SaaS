import { apiClient } from '../apiClient';
import type { ApiResponse } from '../types';

export interface ProductItem {
  id: string;
  sku: string;
  barcode?: string | null;
  name: string;
  costPrice: number;
  sellingPrice: number;
  taxRate: number;
  reorderLevel: number;
  status: boolean;
}

export interface WarehouseItem {
  id: string;
  branchId: string;
  name: string;
  code: string;
  isDefault: boolean;
  allowNegativeStock: boolean;
  status: boolean;
}

export interface StockBalanceItem {
  warehouseId: string;
  productId: string;
  quantityOnHand: number;
  reservedQuantity: number;
}

export interface StockLedgerItem {
  id: string;
  warehouseId: string;
  productId: string;
  transactionType: string;
  quantityDelta: number;
  balanceAfter: number;
  unitCost: number;
  referenceType?: string | null;
  referenceId?: string | null;
  notes?: string | null;
  timestampUtc: string;
}

export interface SupplierItem {
  id: string;
  name: string;
  code: string;
  contactPerson?: string | null;
  phone?: string | null;
  email?: string | null;
  outstandingBalance: number;
  status: boolean;
}

export interface PurchaseOrderItem {
  id: string;
  productId: string;
  orderedQty: number;
  receivedQty: number;
  unitCost: number;
  taxRate: number;
  lineTotal: number;
}

export interface PurchaseOrder {
  id: string;
  branchId: string;
  warehouseId: string;
  supplierId: string;
  orderNumber: string;
  orderDate: string;
  status: string;
  subtotal: number;
  taxTotal: number;
  grandTotal: number;
  items: PurchaseOrderItem[];
}

export interface PurchaseBill {
  id: string;
  supplierId: string;
  billNumber: string;
  billDate: string;
  dueDate: string;
  totalAmount: number;
  paidAmount: number;
  status: string;
}

export const operationsService = {
  getWarehouses: () => apiClient.get<ApiResponse<WarehouseItem[]>>('/inventory/warehouses').then((r) => r.data),
  createWarehouse: (payload: { branchId: string; name: string; code: string; isDefault: boolean; allowNegativeStock: boolean }) =>
    apiClient.post<ApiResponse<WarehouseItem>>('/inventory/warehouses', payload).then((r) => r.data),
  getProducts: (search?: string) =>
    apiClient.get<ApiResponse<ProductItem[]>>(`/inventory/products${search ? `?search=${encodeURIComponent(search)}` : ''}`).then((r) => r.data),
  createProduct: (payload: { sku: string; name: string; costPrice: number; sellingPrice: number; taxRate: number; reorderLevel: number; trackBatchExpiry: boolean }) =>
    apiClient.post<ApiResponse<ProductItem>>('/inventory/products', payload).then((r) => r.data),
  getStock: (warehouseId?: string) =>
    apiClient.get<ApiResponse<StockBalanceItem[]>>(`/inventory/stock${warehouseId ? `?warehouseId=${warehouseId}` : ''}`).then((r) => r.data),
  getLedger: () => apiClient.get<ApiResponse<StockLedgerItem[]>>('/inventory/ledger').then((r) => r.data),
  adjustStock: (payload: { warehouseId: string; productId: string; transactionType: number; quantityDelta: number; unitCost: number; notes?: string }) =>
    apiClient.post<ApiResponse<StockBalanceDto>>('/inventory/adjustments', payload).then((r) => r.data),

  getSuppliers: () => apiClient.get<ApiResponse<SupplierItem[]>>('/purchase/suppliers').then((r) => r.data),
  createSupplier: (payload: { name: string; code: string; contactPerson?: string; phone?: string; email?: string }) =>
    apiClient.post<ApiResponse<SupplierItem>>('/purchase/suppliers', payload).then((r) => r.data),
  getPurchaseOrders: () => apiClient.get<ApiResponse<PurchaseOrder[]>>('/purchase/orders').then((r) => r.data),
  createPurchaseOrder: (payload: { branchId: string; warehouseId: string; supplierId: string; orderDate: string; notes?: string; items: { productId: string; orderedQty: number; unitCost: number; taxRate: number }[] }) =>
    apiClient.post<ApiResponse<PurchaseOrder>>('/purchase/orders', payload).then((r) => r.data),
  approvePurchaseOrder: (id: string) => apiClient.post<ApiResponse<PurchaseOrder>>(`/purchase/orders/${id}/approve`, {}).then((r) => r.data),
  receiveGoods: (id: string, payload: { receivedDate: string; generateBill: boolean; items: { purchaseOrderItemId: string; receivedQty: number; rejectedQty: number }[] }) =>
    apiClient.post<ApiResponse<unknown>>(`/purchase/orders/${id}/receive`, payload).then((r) => r.data),
  getBills: () => apiClient.get<ApiResponse<PurchaseBill[]>>('/purchase/bills').then((r) => r.data),
  payBill: (id: string, payload: { paymentDate: string; amount: number; paymentMethod: string; referenceNo?: string }) =>
    apiClient.post<ApiResponse<PurchaseBill>>(`/purchase/bills/${id}/pay`, payload).then((r) => r.data),

  getSalesCustomers: () => apiClient.get<ApiResponse<SalesCustomerItem[]>>('/sales/customers').then((r) => r.data),
  createSalesCustomer: (payload: { name: string; code: string; phone?: string; email?: string; creditLimit: number }) =>
    apiClient.post<ApiResponse<SalesCustomerItem>>('/sales/customers', payload).then((r) => r.data),
  getSalesInvoices: () => apiClient.get<ApiResponse<SalesInvoiceItem[]>>('/sales/invoices').then((r) => r.data),
  createSalesInvoice: (payload: {
    branchId: string;
    warehouseId: string;
    customerId: string;
    invoiceDate: string;
    dueDate: string;
    isPosSale: boolean;
    immediatePaymentAmount: number;
    paymentMethod?: string;
    items: { productId: string; quantity: number; unitPrice: number; discountAmount: number; taxRate: number }[];
  }) => apiClient.post<ApiResponse<SalesInvoiceItem>>('/sales/invoices', payload).then((r) => r.data),
  recordSalesPayment: (id: string, payload: { paymentDate: string; amount: number; paymentMethod: string }) =>
    apiClient.post<ApiResponse<SalesInvoiceItem>>(`/sales/invoices/${id}/payments`, payload).then((r) => r.data),

  getLeads: (stage?: string) =>
    apiClient.get<ApiResponse<CrmLeadItem[]>>(`/crm/leads${stage ? `?stage=${encodeURIComponent(stage)}` : ''}`).then((r) => r.data),
  createLead: (payload: { name: string; company?: string; phone?: string; email?: string; source: string; estimatedValue: number }) =>
    apiClient.post<ApiResponse<CrmLeadItem>>('/crm/leads', payload).then((r) => r.data),
  moveLeadStage: (id: string, stage: number, lostReason?: string) =>
    apiClient.patch<ApiResponse<CrmLeadItem>>(`/crm/leads/${id}/stage`, { stage, lostReason }).then((r) => r.data),
  convertLead: (id: string) => apiClient.post<ApiResponse<SalesCustomerItem>>(`/crm/leads/${id}/convert`, {}).then((r) => r.data),

  getServicesCatalog: () => apiClient.get<ApiResponse<ServiceCatalogItem[]>>('/appointments/services').then((r) => r.data),
  createServiceCatalog: (payload: { name: string; code: string; durationMinutes: number; price: number }) =>
    apiClient.post<ApiResponse<ServiceCatalogItem>>('/appointments/services', payload).then((r) => r.data),
  getBookings: () => apiClient.get<ApiResponse<AppointmentBookingItem[]>>('/appointments/bookings').then((r) => r.data),
  createBooking: (payload: { branchId: string; serviceId: string; customerName: string; customerPhone?: string; staffUserId?: string; startAtUtc: string; notes?: string }) =>
    apiClient.post<ApiResponse<AppointmentBookingItem>>('/appointments/bookings', payload).then((r) => r.data),
  updateBookingStatus: (id: string, status: number) =>
    apiClient.patch<ApiResponse<AppointmentBookingItem>>(`/appointments/bookings/${id}/status?status=${status}`, {}).then((r) => r.data),

  getAccounts: () => apiClient.get<ApiResponse<LedgerAccountItem[]>>('/accounting/accounts').then((r) => r.data),
  getJournals: () => apiClient.get<ApiResponse<JournalEntryItem[]>>('/accounting/journals').then((r) => r.data),
  postJournal: (payload: { entryDate: string; description: string; lines: { accountId: string; debitAmount: number; creditAmount: number; memo?: string }[] }) =>
    apiClient.post<ApiResponse<JournalEntryItem>>('/accounting/journals', payload).then((r) => r.data),
  reverseJournal: (id: string) => apiClient.post<ApiResponse<JournalEntryItem>>(`/accounting/journals/${id}/reverse`, {}).then((r) => r.data),
  getTrialBalance: () => apiClient.get<ApiResponse<TrialBalanceRow[]>>('/accounting/trial-balance').then((r) => r.data),
  getFinancialSummary: () => apiClient.get<ApiResponse<FinancialSummary>>('/accounting/summary').then((r) => r.data),

  getEmployees: () => apiClient.get<ApiResponse<EmployeeItem[]>>('/hr/employees').then((r) => r.data),
  createEmployee: (payload: { branchId: string; employeeCode: string; fullName: string; email?: string; phone?: string; joinDate: string; baseSalary: number; allowances: number; deductions: number }) =>
    apiClient.post<ApiResponse<EmployeeItem>>('/hr/employees', payload).then((r) => r.data),
  getLeaves: () => apiClient.get<ApiResponse<LeaveRequestItem[]>>('/hr/leaves').then((r) => r.data),
  createLeave: (payload: { employeeId: string; leaveType: string; startDate: string; endDate: string; reason?: string }) =>
    apiClient.post<ApiResponse<LeaveRequestItem>>('/hr/leaves', payload).then((r) => r.data),
  decideLeave: (id: string, approve: boolean) =>
    apiClient.post<ApiResponse<LeaveRequestItem>>(`/hr/leaves/${id}/decide?approve=${approve}`, {}).then((r) => r.data),
  getPayrollRuns: () => apiClient.get<ApiResponse<PayrollRunItem[]>>('/hr/payroll').then((r) => r.data),
  generatePayroll: (year: number, month: number) =>
    apiClient.post<ApiResponse<PayrollRunItem>>(`/hr/payroll/generate?year=${year}&month=${month}`, {}).then((r) => r.data),
  approvePayroll: (id: string) => apiClient.post<ApiResponse<PayrollRunItem>>(`/hr/payroll/${id}/approve`, {}).then((r) => r.data),

  getProjects: () => apiClient.get<ApiResponse<ProjectItem[]>>('/projects').then((r) => r.data),
  createProject: (payload: { code: string; name: string; description?: string; startDate: string; dueDate?: string }) =>
    apiClient.post<ApiResponse<ProjectItem>>('/projects', payload).then((r) => r.data),
  addProjectTask: (projectId: string, payload: { title: string; priority: string; dueDate?: string }) =>
    apiClient.post<ApiResponse<ProjectTaskItem>>(`/projects/${projectId}/tasks`, payload).then((r) => r.data),
  updateTaskStatus: (taskId: string, status: number, addHours = 0) =>
    apiClient.patch<ApiResponse<ProjectTaskItem>>(`/projects/tasks/${taskId}/status`, { status, addHours }).then((r) => r.data),

  getDocuments: (category?: string) =>
    apiClient.get<ApiResponse<DocumentItem[]>>(`/documents${category ? `?category=${encodeURIComponent(category)}` : ''}`).then((r) => r.data),
  uploadDocument: (formData: FormData) =>
    apiClient.post<ApiResponse<DocumentItem>>('/documents/upload', formData, { headers: { 'Content-Type': 'multipart/form-data' } }).then((r) => r.data),
  deleteDocument: (id: string) => apiClient.delete<ApiResponse<null>>(`/documents/${id}`).then((r) => r.data),
  sendDocumentEmail: (id: string, payload: { toEmail: string; subject?: string; message?: string }) =>
    apiClient.post<ApiResponse<unknown>>(`/documents/${id}/send-email`, payload).then((r) => r.data),

  getExecutiveSummary: () => apiClient.get<ApiResponse<ExecutiveDashboardSummary>>('/dashboard/summary').then((r) => r.data),
};

export interface ProjectTaskItem {
  id: string;
  projectId: string;
  title: string;
  priority: string;
  status: string;
  dueDate?: string | null;
  loggedHours: number;
}

export interface ProjectItem {
  id: string;
  code: string;
  name: string;
  description?: string | null;
  startDate: string;
  dueDate?: string | null;
  status: string;
  tasks: ProjectTaskItem[];
}

export interface DocumentItem {
  id: string;
  category: string;
  title: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  versionNumber: number;
  createdAtUtc: string;
}

export interface ExecutiveDashboardSummary {
  activeBranches: number;
  activeMembers: number;
  activeProducts: number;
  totalSalesAmount: number;
  totalPurchaseBills: number;
  openCrmLeads: number;
  upcomingAppointments: number;
  activeEmployees: number;
  activeProjects: number;
  storedDocuments: number;
  garageJobCards: number;
  tuitionStudents: number;
}

export interface LedgerAccountItem {
  id: string;
  code: string;
  name: string;
  accountType: string;
  currentBalance: number;
}

export interface JournalEntryItem {
  id: string;
  entryNumber: string;
  entryDate: string;
  description: string;
  status: string;
  totalDebit: number;
  totalCredit: number;
}

export interface TrialBalanceRow {
  accountId: string;
  code: string;
  name: string;
  accountType: string;
  debitBalance: number;
  creditBalance: number;
}

export interface FinancialSummary {
  totalAssets: number;
  totalLiabilities: number;
  totalEquity: number;
  totalIncome: number;
  totalExpense: number;
  netProfit: number;
}

export interface EmployeeItem {
  id: string;
  branchId: string;
  employeeCode: string;
  fullName: string;
  email?: string | null;
  phone?: string | null;
  joinDate: string;
  baseSalary: number;
  allowances: number;
  deductions: number;
}

export interface LeaveRequestItem {
  id: string;
  employeeId: string;
  leaveType: string;
  startDate: string;
  endDate: string;
  days: number;
  status: string;
}

export interface PayrollRunItem {
  id: string;
  year: number;
  month: number;
  runNumber: string;
  status: string;
  totalGross: number;
  totalDeductions: number;
  totalNet: number;
  payslipCount: number;
}

export interface SalesCustomerItem {
  id: string;
  name: string;
  code: string;
  phone?: string | null;
  email?: string | null;
  creditLimit: number;
  outstandingBalance: number;
}

export interface SalesInvoiceItem {
  id: string;
  customerId: string;
  invoiceNumber: string;
  invoiceDate: string;
  dueDate: string;
  status: string;
  grandTotal: number;
  paidAmount: number;
}

export interface CrmLeadItem {
  id: string;
  leadNumber: string;
  name: string;
  company?: string | null;
  phone?: string | null;
  email?: string | null;
  source: string;
  stage: string;
  estimatedValue: number;
  convertedCustomerId?: string | null;
}

export interface ServiceCatalogItem {
  id: string;
  name: string;
  code: string;
  durationMinutes: number;
  price: number;
}

export interface AppointmentBookingItem {
  id: string;
  branchId: string;
  serviceId: string;
  bookingNumber: string;
  customerName: string;
  customerPhone?: string | null;
  staffUserId?: string | null;
  startAtUtc: string;
  endAtUtc: string;
  status: string;
}

interface StockBalanceDto {
  warehouseId: string;
  productId: string;
  quantityOnHand: number;
  reservedQuantity: number;
}
