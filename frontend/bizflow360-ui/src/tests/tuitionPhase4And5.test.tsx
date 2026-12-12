import React from 'react';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { ThemeProvider } from '../context/ThemeContext';
import { ToastProvider } from '../context/ToastContext';
import { AuthProvider } from '../context/AuthContext';
import { TuitionExamsPage } from '../pages/tuition/TuitionExamsPage';
import { TuitionDashboardReportsPage } from '../pages/tuition/TuitionDashboardReportsPage';
import { tuitionService } from '../api/services/tuitionService';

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

describe('Tuition Centre Phase 4 & 5 Exams, Dashboard & Reports', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it('1. TuitionExamsPage renders scheduled exams', async () => {
    vi.spyOn(tuitionService, 'getMasters').mockResolvedValue({ success: true, data: [], message: null, errors: null });
    vi.spyOn(tuitionService, 'getCourses').mockResolvedValue({ success: true, data: { items: [], totalCount: 0, page: 1, pageSize: 100 }, message: null, errors: null });
    vi.spyOn(tuitionService, 'getBatches').mockResolvedValue({ success: true, data: { items: [], totalCount: 0, page: 1, pageSize: 100 }, message: null, errors: null });
    vi.spyOn(tuitionService, 'getExams').mockResolvedValue({
      success: true,
      data: {
        items: [
          {
            id: 'ex1',
            examName: 'NEET Mock 1',
            examTypeId: 'et1',
            examTypeName: 'Mock Exam',
            courseId: 'c1',
            courseName: 'NEET',
            batchId: 'b1',
            batchName: 'Batch A',
            subjectId: null,
            subjectName: 'Biology',
            examDate: '2026-12-15',
            maxMarks: 100,
            passMarks: 35,
            status: true,
            resultCount: 12,
          },
        ],
        totalCount: 1,
        page: 1,
        pageSize: 10,
      },
      message: null,
      errors: null,
    });

    renderWithProviders(<TuitionExamsPage />);

    await waitFor(() => {
      expect(screen.getByText('NEET Mock 1')).toBeInTheDocument();
      expect(screen.getByText(/Mock Exam/i)).toBeInTheDocument();
    });
  });

  it('2. TuitionDashboardReportsPage renders backend KPIs and reports', async () => {
    vi.spyOn(tuitionService, 'getBranches').mockResolvedValue({ success: true, data: [], message: null, errors: null });
    vi.spyOn(tuitionService, 'getMasters').mockResolvedValue({ success: true, data: [], message: null, errors: null });
    vi.spyOn(tuitionService, 'getDashboard').mockResolvedValue({
      success: true,
      data: {
        totalStudents: 45,
        activeStudents: 42,
        newAdmissionsThisMonth: 5,
        activeCourses: 4,
        activeBatches: 6,
        activeTeachers: 8,
        todayAttendanceTotal: 40,
        todayAttendancePresent: 36,
        todayAttendancePercentage: 90,
        monthlyFeeCollection: 75000,
        pendingFees: 12000,
        overdueFees: 3000,
        upcomingExamsCount: 2,
        upcomingExams: [],
      },
      message: null,
      errors: null,
    });
    vi.spyOn(tuitionService, 'getEnrollmentSummary').mockResolvedValue({
      success: true,
      data: [{ courseId: 'c1', courseName: 'NEET', batchId: 'b1', batchName: 'NEET Batch 1', activeStudentsCount: 25, maxCapacity: 30 }],
      message: null,
      errors: null,
    });
    vi.spyOn(tuitionService, 'getOutstandingReport').mockResolvedValue({
      success: true,
      data: [],
      message: null,
      errors: null,
    });

    renderWithProviders(<TuitionDashboardReportsPage />);

    await waitFor(() => {
      expect(screen.getByText('42')).toBeInTheDocument();
      expect(screen.getByText('90%')).toBeInTheDocument();
      expect(screen.getByText('75000.00')).toBeInTheDocument();
      expect(screen.getByText(/NEET Batch 1/i)).toBeInTheDocument();
    });
  });
});
