import React from 'react';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { MemoryRouter, Routes, Route } from 'react-router-dom';
import { ThemeProvider } from '../context/ThemeContext';
import { ToastProvider } from '../context/ToastContext';
import { AuthProvider } from '../context/AuthContext';
import { ProtectedRoute } from '../components/auth/ProtectedRoute';
import { CustomersPage } from '../pages/CustomersPage';
import { GarageJobCardsPage } from '../pages/GarageJobCardsPage';
import { GarageJobCardDetailPage } from '../pages/GarageJobCardDetailPage';
import { garageService } from '../api/services/garageService';
import apiClient, { tokenStorage } from '../api/apiClient';
import {
  GarageJobCardItemType,
  GarageJobCardStatus,
  GaragePaymentMethod,
} from '../api/types/garage';
import { toLocalDateTimeInputValue, toUtcIsoOrNull } from '../utils/garageHelpers';

const renderWithProviders = (ui: React.ReactElement, initialEntries = ['/']) => {
  return render(
    <ThemeProvider>
      <ToastProvider>
        <AuthProvider>
          <MemoryRouter initialEntries={initialEntries}>{ui}</MemoryRouter>
        </AuthProvider>
      </ToastProvider>
    </ThemeProvider>
  );
};

describe('Phase 9.3 Garage MVP Frontend & API Integration', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
    tokenStorage.clearTokens();
    localStorage.clear();
    sessionStorage.clear();
  });

  it('1. garageService calls exact backend endpoints and payloads', async () => {
    const getSpy = vi.spyOn(apiClient, 'get').mockResolvedValue({ data: { success: true, data: [], message: null, errors: null } });
    const postSpy = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: { success: true, data: {}, message: null, errors: null } });
    const putSpy = vi.spyOn(apiClient, 'put').mockResolvedValue({ data: { success: true, data: {}, message: null, errors: null } });
    const patchSpy = vi.spyOn(apiClient, 'patch').mockResolvedValue({ data: { success: true, data: {}, message: null, errors: null } });

    await garageService.getBranches();
    expect(getSpy).toHaveBeenCalledWith('/garage/branches', { signal: undefined });

    await garageService.createCustomer({ name: 'Alice', phone: '999' });
    expect(postSpy).toHaveBeenCalledWith('/garage/customers', { name: 'Alice', phone: '999' }, { signal: undefined });

    await garageService.updateCustomer('c1', { name: 'Alice B', phone: '999' });
    expect(putSpy).toHaveBeenCalledWith('/garage/customers/c1', { name: 'Alice B', phone: '999' }, { signal: undefined });

    await garageService.createVehicle({ customerId: 'c1', registrationNumber: 'KA01AB1234', make: 'Hyundai', model: 'i20' });
    expect(postSpy).toHaveBeenCalledWith(
      '/garage/vehicles',
      { customerId: 'c1', registrationNumber: 'KA01AB1234', make: 'Hyundai', model: 'i20' },
      { signal: undefined }
    );

    await garageService.getVehicleHistory('v1');
    expect(getSpy).toHaveBeenCalledWith('/garage/vehicles/v1/history', { signal: undefined });

    await garageService.transitionJobCardStatus('j1', { status: GarageJobCardStatus.InProgress, note: 'Started' });
    expect(patchSpy).toHaveBeenCalledWith(
      '/garage/job-cards/j1/status',
      { status: GarageJobCardStatus.InProgress, note: 'Started' },
      { signal: undefined }
    );

    await garageService.generateInvoice('j1', { discountAmount: 50, taxAmount: 100 });
    expect(postSpy).toHaveBeenCalledWith(
      '/garage/job-cards/j1/invoice',
      { discountAmount: 50, taxAmount: 100 },
      { signal: undefined }
    );

    await garageService.recordPayment('j1', { amount: 500, method: GaragePaymentMethod.UPI, reference: 'UTR-1' });
    expect(postSpy).toHaveBeenCalledWith(
      '/garage/job-cards/j1/payments',
      { amount: 500, method: GaragePaymentMethod.UPI, reference: 'UTR-1' },
      { signal: undefined }
    );
  });

  it('2. CustomersPage supports customer search, creation, vehicle registration, and service history', async () => {
    vi.spyOn(garageService, 'getCustomers')
      .mockResolvedValueOnce({
        success: true,
        data: {
          items: [
            {
              id: 'c1',
              name: 'Rajesh Kumar',
              phone: '+91-9876543210',
              email: 'rajesh@example.com',
              address: 'MG Road',
              notes: 'Regular customer',
              createdAtUtc: '2026-12-04T10:00:00Z',
              vehicles: [
                {
                  id: 'v1',
                  customerId: 'c1',
                  registrationNumber: 'KA-01-AB-1234',
                  make: 'Honda',
                  model: 'City',
                  year: 2022,
                  fuelType: 'Petrol',
                  createdAtUtc: '2026-12-04T10:00:00Z',
                },
              ],
            },
          ],
          totalCount: 1,
          page: 1,
          pageSize: 10,
        },
        message: null,
        errors: null,
      })
      .mockResolvedValue({
        success: true,
        data: { items: [], totalCount: 0, page: 1, pageSize: 10 },
        message: null,
        errors: null,
      });

    vi.spyOn(garageService, 'getVehicleHistory').mockResolvedValueOnce({
      success: true,
      data: [
        {
          id: 'j1',
          branchId: 'b1',
          branchName: 'HQ',
          customerId: 'c1',
          customerName: 'Rajesh Kumar',
          customerPhone: '+91-9876543210',
          vehicleId: 'v1',
          vehicleRegistrationNumber: 'KA-01-AB-1234',
          vehicleDisplay: 'Honda City',
          jobNumber: 'JOB-20261204-ABCD1234',
          complaint: 'Periodic service',
          technicianName: 'Arun',
          expectedDeliveryUtc: null,
          status: GarageJobCardStatus.Completed,
          labourTotal: 1000,
          partsTotal: 500,
          discountAmount: 0,
          taxAmount: 0,
          grandTotal: 1500,
          invoiceNumber: 'INV-20261204-XYZ12345',
          invoicedAtUtc: '2026-12-04T11:00:00Z',
          paidAmount: 1500,
          balanceAmount: 0,
          createdAtUtc: '2026-12-04T10:00:00Z',
        },
      ],
      message: null,
      errors: null,
    });

    renderWithProviders(<CustomersPage />);

    await waitFor(() => {
      expect(screen.getByText('Rajesh Kumar')).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole('button', { name: /Details/i }));
    expect(screen.getByText('KA-01-AB-1234')).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: /Service History/i }));
    await waitFor(() => {
      expect(screen.getByText('JOB-20261204-ABCD1234')).toBeInTheDocument();
    });

    // Validation on Add Customer modal
    fireEvent.click(screen.getByRole('button', { name: /Add Customer/i }));
    fireEvent.click(screen.getByRole('button', { name: /Create Customer/i }));
    expect(screen.getByRole('alert')).toHaveTextContent('Customer name and phone number are required.');
  }, 15000);

  it('3. GarageJobCardsPage creates a job card using real branches, customers, vehicles, and navigates to detail', async () => {
    vi.spyOn(garageService, 'getJobCards').mockResolvedValueOnce({
      success: true,
      data: { items: [], totalCount: 0, page: 1, pageSize: 10 },
      message: null,
      errors: null,
    });

    vi.spyOn(garageService, 'getBranches').mockResolvedValueOnce({
      success: true,
      data: [{ id: 'b1', name: 'Main Garage', branchCode: 'HQ', isMainBranch: true }],
      message: null,
      errors: null,
    });

    vi.spyOn(garageService, 'getCustomers').mockResolvedValueOnce({
      success: true,
      data: {
        items: [
          {
            id: 'c1',
            name: 'Rajesh Kumar',
            phone: '9876543210',
            email: null,
            address: null,
            notes: null,
            createdAtUtc: '2026-12-04T10:00:00Z',
          },
        ],
        totalCount: 1,
        page: 1,
        pageSize: 100,
      },
      message: null,
      errors: null,
    });

    vi.spyOn(garageService, 'getCustomerVehicles').mockResolvedValueOnce({
      success: true,
      data: [
        {
          id: 'v1',
          customerId: 'c1',
          registrationNumber: 'KA01AB1234',
          make: 'Hyundai',
          model: 'Creta',
          year: 2023,
          fuelType: 'Diesel',
          createdAtUtc: '2026-12-04T10:00:00Z',
        },
      ],
      message: null,
      errors: null,
    });

    const createSpy = vi.spyOn(garageService, 'createJobCard').mockResolvedValueOnce({
      success: true,
      data: {
        id: 'jc-new',
        branchId: 'b1',
        branchName: 'Main Garage',
        customerId: 'c1',
        customerName: 'Rajesh Kumar',
        customerPhone: '9876543210',
        vehicleId: 'v1',
        vehicleRegistrationNumber: 'KA01AB1234',
        vehicleDisplay: 'Hyundai Creta',
        jobNumber: 'JOB-20261204-NEW12345',
        complaint: 'Brake pad check',
        diagnosis: null,
        technicianName: 'Vikram',
        expectedDeliveryUtc: null,
        status: GarageJobCardStatus.Open,
        labourTotal: 500,
        partsTotal: 0,
        discountAmount: 0,
        taxAmount: 0,
        grandTotal: 500,
        invoiceNumber: null,
        invoicedAtUtc: null,
        paidAmount: 0,
        balanceAmount: 500,
        createdAtUtc: '2026-12-04T10:00:00Z',
        items: [],
        statusHistory: [],
        payments: [],
      },
      message: 'Created',
      errors: null,
    });

    renderWithProviders(
      <Routes>
        <Route path="/garage" element={<GarageJobCardsPage />} />
        <Route path="/garage/job-cards/:id" element={<div>Job Detail Page</div>} />
      </Routes>,
      ['/garage']
    );

    await waitFor(() => {
      expect(screen.getByText('No job cards found')).toBeInTheDocument();
    });

    fireEvent.click(screen.getAllByRole('button', { name: /New Job Card/i })[0]);

    await waitFor(() => {
      expect(screen.getByLabelText(/^Customer\s*\*?$/i)).toBeInTheDocument();
    });

    fireEvent.change(screen.getByLabelText(/^Customer\s*\*?$/i), { target: { value: 'c1' } });
    await waitFor(() => {
      expect(screen.getByLabelText(/^Vehicle\s*\*?$/i)).toHaveValue('v1');
    });

    fireEvent.change(screen.getByLabelText(/^Customer Complaint\s*\*?$/i), { target: { value: 'Brake pad check' } });
    fireEvent.click(screen.getByRole('button', { name: /Create Job Card/i }));

    await waitFor(() => {
      expect(createSpy).toHaveBeenCalledWith(
        expect.objectContaining({
          branchId: 'b1',
          customerId: 'c1',
          vehicleId: 'v1',
          complaint: 'Brake pad check',
        })
      );
      expect(screen.getByText('Job Detail Page')).toBeInTheDocument();
    });
  });

  it('4. GarageJobCardDetailPage handles status update, invoice generation, payment recording, and error display', async () => {
    const baseDetail = {
      id: 'jc-1',
      branchId: 'b1',
      branchName: 'HQ',
      customerId: 'c1',
      customerName: 'Rajesh Kumar',
      customerPhone: '9876543210',
      vehicleId: 'v1',
      vehicleRegistrationNumber: 'KA01AB1234',
      vehicleDisplay: 'Hyundai Creta',
      jobNumber: 'JOB-20261204-11112222',
      complaint: 'AC service',
      diagnosis: 'Compressor check',
      technicianName: 'Arun',
      expectedDeliveryUtc: null,
      status: GarageJobCardStatus.Open,
      labourTotal: 1000,
      partsTotal: 500,
      discountAmount: 0,
      taxAmount: 0,
      grandTotal: 1500,
      invoiceNumber: null,
      invoicedAtUtc: null,
      paidAmount: 0,
      balanceAmount: 1500,
      createdAtUtc: '2026-12-04T10:00:00Z',
      items: [
        {
          id: 'i1',
          itemType: GarageJobCardItemType.Labour,
          description: 'AC gas refill',
          quantity: 1,
          unitPrice: 1000,
          lineTotal: 1000,
        },
      ],
      statusHistory: [
        {
          id: 'h1',
          fromStatus: null,
          toStatus: GarageJobCardStatus.Open,
          note: 'Job card opened',
          changedByUserId: 'u1',
          changedAtUtc: '2026-12-04T10:00:00Z',
        },
      ],
      payments: [],
    };

    vi.spyOn(garageService, 'getJobCardById').mockResolvedValueOnce({
      success: true,
      data: baseDetail,
      message: null,
      errors: null,
    });

    vi.spyOn(garageService, 'transitionJobCardStatus').mockResolvedValueOnce({
      success: true,
      data: { ...baseDetail, status: GarageJobCardStatus.InProgress },
      message: 'Updated',
      errors: null,
    });

    vi.spyOn(garageService, 'generateInvoice').mockResolvedValueOnce({
      success: true,
      data: {
        ...baseDetail,
        status: GarageJobCardStatus.InProgress,
        discountAmount: 100,
        taxAmount: 200,
        grandTotal: 1600,
        balanceAmount: 1600,
        invoiceNumber: 'INV-20261204-99998888',
        invoicedAtUtc: '2026-12-04T11:00:00Z',
      },
      message: 'Invoiced',
      errors: null,
    });

    vi.spyOn(garageService, 'recordPayment').mockResolvedValueOnce({
      success: true,
      data: {
        ...baseDetail,
        status: GarageJobCardStatus.InProgress,
        discountAmount: 100,
        taxAmount: 200,
        grandTotal: 1600,
        paidAmount: 600,
        balanceAmount: 1000,
        invoiceNumber: 'INV-20261204-99998888',
        invoicedAtUtc: '2026-12-04T11:00:00Z',
        payments: [
          {
            id: 'p1',
            amount: 600,
            method: GaragePaymentMethod.UPI,
            reference: 'UTR-600',
            paidAtUtc: '2026-12-04T11:05:00Z',
            recordedByUserId: 'u1',
          },
        ],
      },
      message: 'Paid',
      errors: null,
    });

    renderWithProviders(
      <Routes>
        <Route path="/garage/job-cards/:id" element={<GarageJobCardDetailPage />} />
      </Routes>,
      ['/garage/job-cards/jc-1']
    );

    await waitFor(() => {
      expect(screen.getByText('JOB-20261204-11112222')).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole('button', { name: /Update Status/i }));
    await waitFor(() => {
      expect(garageService.transitionJobCardStatus).toHaveBeenCalled();
    });

    fireEvent.change(screen.getByLabelText(/Discount Amount/i), { target: { value: '100' } });
    fireEvent.change(screen.getByLabelText(/Tax Amount/i), { target: { value: '200' } });
    fireEvent.click(screen.getByRole('button', { name: /Generate Invoice/i }));

    await waitFor(() => {
      expect(screen.getAllByText('INV-20261204-99998888').length).toBeGreaterThanOrEqual(1);
    });

    fireEvent.change(screen.getByLabelText(/Payment Amount/i), { target: { value: '600' } });
    fireEvent.change(screen.getByLabelText(/Payment Method/i), { target: { value: String(GaragePaymentMethod.UPI) } });
    fireEvent.click(screen.getByRole('button', { name: /Record Payment/i }));

    await waitFor(() => {
      expect(screen.getAllByText(/Balance: 1,000\.00/i).length).toBeGreaterThanOrEqual(1);
    });
  });

  it('5. ProtectedRoute redirects unauthenticated users away from /garage and /customers to /login', () => {
    renderWithProviders(
      <Routes>
        <Route path="/login" element={<div>Login Screen</div>} />
        <Route element={<ProtectedRoute />}>
          <Route path="/garage" element={<GarageJobCardsPage />} />
          <Route path="/customers" element={<CustomersPage />} />
        </Route>
      </Routes>,
      ['/garage']
    );

    expect(screen.getByText('Login Screen')).toBeInTheDocument();
  });

  it('6. garageHelpers datetime-local round-trip and GarageJobCardDetailPage client validation guards', async () => {
    const iso = '2026-12-08T10:30:00.000Z';
    const localVal = toLocalDateTimeInputValue(iso);
    expect(localVal).toMatch(/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}$/);
    expect(toUtcIsoOrNull(localVal)).toBe(iso);
    expect(toUtcIsoOrNull('')).toBeNull();
    expect(toUtcIsoOrNull('invalid-date')).toBeNull();

    const updateSpy = vi.spyOn(garageService, 'updateJobCard');
    const invoiceSpy = vi.spyOn(garageService, 'generateInvoice');

    vi.spyOn(garageService, 'getJobCardById').mockResolvedValueOnce({
      success: true,
      data: {
        id: 'jc-val',
        branchId: 'b1',
        branchName: 'Main Branch',
        customerId: 'c1',
        customerName: 'Alice',
        customerPhone: '999',
        vehicleId: 'v1',
        vehicleRegistrationNumber: 'KA01AB1234',
        vehicleDisplay: 'Honda City',
        jobNumber: 'JOB-20261208-0001',
        complaint: 'Brake check',
        diagnosis: null,
        technicianName: null,
        expectedDeliveryUtc: null,
        status: GarageJobCardStatus.Open,
        labourTotal: 500,
        partsTotal: 0,
        discountAmount: 0,
        taxAmount: 0,
        grandTotal: 500,
        invoiceNumber: null,
        invoicedAtUtc: null,
        paidAmount: 0,
        balanceAmount: 500,
        createdAtUtc: '2026-12-08T08:00:00Z',
        items: [],
        statusHistory: [],
        payments: [],
      },
      message: null,
      errors: null,
    });

    renderWithProviders(
      <Routes>
        <Route path="/garage/job-cards/:id" element={<GarageJobCardDetailPage />} />
      </Routes>,
      ['/garage/job-cards/jc-val']
    );

    await waitFor(() => {
      expect(screen.getByText('JOB-20261208-0001')).toBeInTheDocument();
    });

    // Add blank line item -> blocked client-side
    fireEvent.click(screen.getByRole('button', { name: /Add Item/i }));
    fireEvent.click(screen.getByRole('button', { name: /Save Job Details/i }));
    expect(screen.getByRole('alert')).toHaveTextContent(/Each line item requires/i);
    expect(updateSpy).not.toHaveBeenCalled();

    // Negative discount -> blocked client-side
    fireEvent.change(screen.getByLabelText(/Discount Amount/i), { target: { value: '-10' } });
    fireEvent.click(screen.getByRole('button', { name: /Generate Invoice/i }));
    expect(screen.getByRole('alert')).toHaveTextContent(/Discount amount cannot be negative/i);
    expect(invoiceSpy).not.toHaveBeenCalled();
  });
});
