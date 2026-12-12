import { describe, it, expect, beforeEach, vi } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { ThemeProvider } from '../context/ThemeContext';
import { ToastProvider } from '../context/ToastContext';
import { AuthProvider } from '../context/AuthContext';
import { tuitionService } from '../api/services/tuitionService';
import { TuitionNoticesPage } from '../pages/tuition/TuitionNoticesPage';
import { TuitionInstituteProfilePage } from '../pages/tuition/TuitionInstituteProfilePage';
import { TuitionDashboardReportsPage } from '../pages/tuition/TuitionDashboardReportsPage';
import { TuitionPaymentsPage } from '../pages/tuition/TuitionPaymentsPage';
import { TuitionPaymentStatus } from '../api/types/tuition';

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

describe('Tuition Centre Gap-Fix Enhancements', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it('TuitionInstituteProfilePage loads and saves institute profile', async () => {
    vi.spyOn(tuitionService, 'getInstituteProfile').mockResolvedValue({
      success: true,
      data: {
        id: 'p1',
        instituteName: 'Apex Academy',
        logoUrl: null,
        address: '10 Main Road',
        phoneNumber: '9876543210',
        email: 'hi@apex.test',
        website: null,
        receiptHeader: 'OFFICIAL RECEIPT',
        receiptFooter: 'Thank you',
        authorizedSignatureText: 'Principal',
      },
      message: 'OK',
      errors: null,
    });
    const saveSpy = vi.spyOn(tuitionService, 'saveInstituteProfile').mockResolvedValue({
      success: true,
      data: {
        id: 'p1',
        instituteName: 'Apex Academy',
        logoUrl: null,
        address: '10 Main Road',
        phoneNumber: '9876543210',
        email: 'hi@apex.test',
        website: null,
        receiptHeader: 'OFFICIAL RECEIPT',
        receiptFooter: 'Thank you',
        authorizedSignatureText: 'Principal',
      },
      message: 'Saved',
      errors: null,
    });

    renderWithProviders(<TuitionInstituteProfilePage />);
    await waitFor(() => expect(screen.getByDisplayValue('Apex Academy')).toBeInTheDocument());
    fireEvent.click(screen.getByRole('button', { name: /Save Institute Profile/i }));
    await waitFor(() => expect(saveSpy).toHaveBeenCalledTimes(1));
  });

  it('TuitionNoticesPage lists and publishes notices', async () => {
    vi.spyOn(tuitionService, 'getNotices').mockResolvedValue({
      success: true,
      data: [{
        id: 'n1',
        title: 'Holiday Tomorrow',
        message: 'Centre closed for festival',
        noticeType: 'Holiday',
        targetBatchId: null,
        targetClassId: null,
        startDate: '2026-12-11',
        expiryDate: null,
        createdByUserId: 'u1',
        status: true,
        createdAtUtc: '2026-12-11T00:00:00Z',
      }],
      message: 'OK',
      errors: null,
    });
    vi.spyOn(tuitionService, 'getBatches').mockResolvedValue({ success: true, data: { items: [], totalCount: 0, page: 1, pageSize: 100 }, message: 'OK', errors: null });
    vi.spyOn(tuitionService, 'getMasters').mockResolvedValue({ success: true, data: [], message: 'OK', errors: null });

    renderWithProviders(<TuitionNoticesPage />);
    await waitFor(() => expect(screen.getByText('Holiday Tomorrow')).toBeInTheDocument());
    expect(screen.getByRole('button', { name: /WhatsApp/i })).toBeInTheDocument();
  });

  it('TuitionDashboardReportsPage renders all KPIs, Quick Actions, and Export controls', async () => {
    vi.spyOn(tuitionService, 'getBranches').mockResolvedValue({ success: true, data: [], message: 'OK', errors: null });
    vi.spyOn(tuitionService, 'getMasters').mockResolvedValue({ success: true, data: [], message: 'OK', errors: null });
    vi.spyOn(tuitionService, 'getDashboard').mockResolvedValue({
      success: true,
      data: {
        totalStudents: 25,
        activeStudents: 24,
        newAdmissionsThisMonth: 4,
        activeCourses: 5,
        activeBatches: 6,
        activeTeachers: 3,
        todayAttendanceTotal: 20,
        todayAttendancePresent: 18,
        todayAttendancePercentage: 90,
        monthlyFeeCollection: 24000,
        pendingFees: 5000,
        overdueFees: 1000,
        upcomingExamsCount: 1,
        upcomingExams: [],
        todayAttendanceAbsent: 2,
        currentMonthPendingFees: 3000,
      },
      message: 'OK',
      errors: null,
    });
    vi.spyOn(tuitionService, 'getEnrollmentSummary').mockResolvedValue({ success: true, data: [], message: 'OK', errors: null });
    vi.spyOn(tuitionService, 'getOutstandingReport').mockResolvedValue({ success: true, data: [], message: 'OK', errors: null });
    vi.spyOn(tuitionService, 'getCourseRevenueReport').mockResolvedValue({ success: true, data: [], message: 'OK', errors: null });
    vi.spyOn(tuitionService, 'getPartialPaymentsReport').mockResolvedValue({ success: true, data: [], message: 'OK', errors: null });

    renderWithProviders(<TuitionDashboardReportsPage />);
    await waitFor(() => expect(screen.getByText('24000.00')).toBeInTheDocument());
    expect(screen.getByRole('button', { name: /Export PDF/i })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: /Export Excel/i })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: /Add Student/i })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: /Take Attendance/i })).toBeInTheDocument();
  });

  it('TuitionPaymentsPage renders PDF Receipt and WhatsApp actions for posted payments', async () => {
    vi.spyOn(tuitionService, 'getStudents').mockResolvedValue({ success: true, data: { items: [], totalCount: 0, page: 1, pageSize: 100 }, message: 'OK', errors: null });
    vi.spyOn(tuitionService, 'getMasters').mockResolvedValue({ success: true, data: [], message: 'OK', errors: null });
    vi.spyOn(tuitionService, 'getPayments').mockResolvedValue({
      success: true,
      data: {
        items: [{
          id: 'pay-1',
          paymentNumber: 'TPAY-001',
          studentId: 'st-1',
          admissionNumber: 'ADM-001',
          studentName: 'Arun Kumar',
          paymentMethodId: 'pm-1',
          paymentMethodName: 'UPI',
          paymentDateUtc: '2026-12-11T00:00:00Z',
          amount: 500,
          allocatedAmount: 500,
          unallocatedAmount: 0,
          paymentStatus: TuitionPaymentStatus.Posted,
          referenceNumber: 'UTR-1',
          notes: null,
          recordedByUserId: 'u1',
          allocations: [],
        }],
        totalCount: 1,
        page: 1,
        pageSize: 10,
      },
      message: 'OK',
      errors: null,
    });

    renderWithProviders(<TuitionPaymentsPage />);
    await waitFor(() => expect(screen.getByText('TPAY-001')).toBeInTheDocument());
    expect(screen.getByRole('button', { name: /PDF Receipt/i })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: /WhatsApp/i })).toBeInTheDocument();
  });
});
