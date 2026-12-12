import React from 'react';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { ThemeProvider } from '../context/ThemeContext';
import { ToastProvider } from '../context/ToastContext';
import { AuthProvider } from '../context/AuthContext';
import { TuitionFeesInvoicesPage } from '../pages/tuition/TuitionFeesInvoicesPage';
import { TuitionPaymentsPage } from '../pages/tuition/TuitionPaymentsPage';
import { tuitionService } from '../api/services/tuitionService';
import { TuitionInvoiceStatus, TuitionPaymentStatus } from '../api/types/tuition';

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

describe('Tuition Centre Phase 3 Fees, Invoices & Payments', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it('1. TuitionFeesInvoicesPage renders invoices and generates consolidated monthly invoice', async () => {
    vi.spyOn(tuitionService, 'getStudents').mockResolvedValue({
      success: true,
      data: {
        items: [
          {
            id: 's1',
            admissionNumber: 'ADM-1',
            studentName: 'Arun',
            dateOfBirth: null,
            gender: null,
            phoneNumber: '999',
            email: null,
            studentTypeId: 'st1',
            studentTypeName: 'Competitive',
            requiresGuardian: false,
            classId: null,
            className: null,
            schoolOrCollegeName: null,
            admissionDate: '2026-12-01',
            status: true,
            createdAtUtc: '2026-12-01T00:00:00Z',
          },
        ],
        totalCount: 1,
        page: 1,
        pageSize: 100,
      },
      message: null,
      errors: null,
    });
    vi.spyOn(tuitionService, 'getCourses').mockResolvedValue({ success: true, data: { items: [], totalCount: 0, page: 1, pageSize: 100 }, message: null, errors: null });
    vi.spyOn(tuitionService, 'getMasters').mockResolvedValue({ success: true, data: [], message: null, errors: null });
    vi.spyOn(tuitionService, 'getFeePlans').mockResolvedValue({ success: true, data: { items: [], totalCount: 0, page: 1, pageSize: 50 }, message: null, errors: null });
    vi.spyOn(tuitionService, 'getInvoices').mockResolvedValue({
      success: true,
      data: {
        items: [
          {
            id: 'inv1',
            invoiceNumber: 'TINV-20261209-001',
            studentId: 's1',
            admissionNumber: 'ADM-1',
            studentName: 'Arun',
            billingMonth: '2026-12',
            issueDate: '2026-12-09',
            dueDate: '2026-12-19',
            subtotal: 6000,
            discountAmount: 0,
            taxAmount: 0,
            grandTotal: 6000,
            paidAmount: 0,
            balanceAmount: 6000,
            invoiceStatus: TuitionInvoiceStatus.Issued,
            notes: null,
            items: [],
          },
        ],
        totalCount: 1,
        page: 1,
        pageSize: 10,
      },
      message: null,
      errors: null,
    });

    const genSpy = vi.spyOn(tuitionService, 'generateConsolidatedMonthlyInvoice').mockResolvedValue({
      success: true,
      data: {
        id: 'inv2',
        invoiceNumber: 'TINV-20261209-002',
        studentId: 's1',
        admissionNumber: 'ADM-1',
        studentName: 'Arun',
        billingMonth: '2026-12',
        issueDate: '2026-12-09',
        dueDate: '2026-12-19',
        subtotal: 6000,
        discountAmount: 0,
        taxAmount: 0,
        grandTotal: 6000,
        paidAmount: 0,
        balanceAmount: 6000,
        invoiceStatus: TuitionInvoiceStatus.Issued,
        notes: null,
        items: [],
      },
      message: null,
      errors: null,
    });

    renderWithProviders(<TuitionFeesInvoicesPage />);

    await waitFor(() => {
      expect(screen.getByText('TINV-20261209-001')).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole('button', { name: /Consolidated Monthly Bill/i }));
    fireEvent.click(screen.getByRole('button', { name: /Generate & Issue/i }));

    await waitFor(() => {
      expect(genSpy).toHaveBeenCalled();
    });
  });

  it('2. TuitionPaymentsPage loads API-driven payment methods and displays payments', async () => {
    vi.spyOn(tuitionService, 'getStudents').mockResolvedValue({ success: true, data: { items: [], totalCount: 0, page: 1, pageSize: 100 }, message: null, errors: null });
    vi.spyOn(tuitionService, 'getMasters').mockResolvedValue({
      success: true,
      data: [{ id: 'pm-upi', name: 'UPI', code: 'UPI', displayOrder: 1, status: true }],
      message: null,
      errors: null,
    });
    vi.spyOn(tuitionService, 'getPayments').mockResolvedValue({
      success: true,
      data: {
        items: [
          {
            id: 'pay1',
            paymentNumber: 'TPAY-20261209-001',
            studentId: 's1',
            admissionNumber: 'ADM-1',
            studentName: 'Arun',
            paymentMethodId: 'pm-upi',
            paymentMethodName: 'UPI',
            amount: 3000,
            allocatedAmount: 3000,
            unallocatedAmount: 0,
            paymentDateUtc: '2026-12-09T10:00:00Z',
            referenceNumber: 'UTR-123',
            notes: null,
            paymentStatus: TuitionPaymentStatus.Posted,
            recordedByUserId: 'u1',
            allocations: [],
          },
        ],
        totalCount: 1,
        page: 1,
        pageSize: 10,
      },
      message: null,
      errors: null,
    });

    renderWithProviders(<TuitionPaymentsPage />);

    await waitFor(() => {
      expect(screen.getByText('TPAY-20261209-001')).toBeInTheDocument();
      expect(screen.getByText('UPI')).toBeInTheDocument();
    });
  });
});
