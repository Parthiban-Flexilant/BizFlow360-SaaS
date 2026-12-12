import React from 'react';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { MemoryRouter, Routes, Route } from 'react-router-dom';
import { ThemeProvider } from '../context/ThemeContext';
import { ToastProvider } from '../context/ToastContext';
import { AuthProvider } from '../context/AuthContext';
import { TuitionMastersPage } from '../pages/tuition/TuitionMastersPage';
import { TuitionStudentsPage } from '../pages/tuition/TuitionStudentsPage';
import { TuitionEnrollmentsPage } from '../pages/tuition/TuitionEnrollmentsPage';
import { OnboardOrganizationModal } from '../components/auth/OnboardOrganizationModal';
import { tuitionService } from '../api/services/tuitionService';
import { BusinessType } from '../api/types';
import { TuitionEnrollmentStatus } from '../api/types/tuition';

const renderWithProviders = (ui: React.ReactElement, initialEntries = ['/']) =>
  render(
    <ThemeProvider>
      <ToastProvider>
        <AuthProvider>
          <MemoryRouter initialEntries={initialEntries}>{ui}</MemoryRouter>
        </AuthProvider>
      </ToastProvider>
    </ThemeProvider>
  );

describe('Tuition Centre Phase 1 Frontend Integration', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it('1. OnboardOrganizationModal exposes BusinessType.Education (8)', () => {
    renderWithProviders(<OnboardOrganizationModal isOpen={true} canDismiss={true} />);
    const select = screen.getByLabelText(/Business Type/i) as HTMLSelectElement;
    const option = Array.from(select.options).find((o) => o.value === String(BusinessType.Education));
    expect(option).toBeDefined();
    expect(option?.textContent).toMatch(/Education/i);
  });

  it('2. TuitionMastersPage renders API masters and supports soft-delete & restore', async () => {
    vi.spyOn(tuitionService, 'getMasters').mockResolvedValue({
      success: true,
      data: [
        { id: 'm1', name: 'Mathematics', code: 'MAT', displayOrder: 1, status: true },
        { id: 'm2', name: 'Old Subject', code: 'OLD', displayOrder: 2, status: false },
      ],
      message: null,
      errors: null,
    });
    const restoreSpy = vi.spyOn(tuitionService, 'restoreMaster').mockResolvedValue({
      success: true,
      data: { id: 'm2', name: 'Old Subject', code: 'OLD', displayOrder: 2, status: true },
      message: null,
      errors: null,
    });

    renderWithProviders(<TuitionMastersPage defaultMaster="subjects" title="Subjects" />);

    await waitFor(() => {
      expect(screen.getByText('Mathematics')).toBeInTheDocument();
      expect(screen.getByText('Old Subject')).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole('button', { name: /Restore/i }));
    await waitFor(() => {
      expect(restoreSpy).toHaveBeenCalledWith('subjects', 'm2');
    });
  });

  it('3. TuitionStudentsPage loads API-driven dropdowns and enforces guardian for School students', async () => {
    vi.spyOn(tuitionService, 'getMasters').mockImplementation(async (masterType) => {
      if (masterType === 'student-types') {
        return {
          success: true,
          data: [{ id: 'st-school', name: 'School', code: 'SCH', displayOrder: 1, status: true, requiresGuardian: true }],
          message: null,
          errors: null,
        };
      }
      if (masterType === 'classes') {
        return {
          success: true,
          data: [{ id: 'cls-10', name: 'Class 10', code: 'CLS10', displayOrder: 10, status: true }],
          message: null,
          errors: null,
        };
      }
      return {
        success: true,
        data: [{ id: 'rel-1', name: 'Father', code: 'FTH', displayOrder: 1, status: true }],
        message: null,
        errors: null,
      };
    });

    vi.spyOn(tuitionService, 'getStudents').mockResolvedValue({
      success: true,
      data: { items: [], totalCount: 0, page: 1, pageSize: 10 },
      message: null,
      errors: null,
    });
    const createSpy = vi.spyOn(tuitionService, 'createStudent');

    renderWithProviders(
      <Routes>
        <Route path="/tuition/students" element={<TuitionStudentsPage />} />
      </Routes>,
      ['/tuition/students']
    );

    await waitFor(() => {
      expect(screen.getByText(/No students found/i)).toBeInTheDocument();
    });

    fireEvent.click(screen.getAllByRole('button', { name: /Add Student/i })[0]);
    fireEvent.change(screen.getByLabelText(/Student Name/i), { target: { value: 'Arun' } });
    fireEvent.change(screen.getByLabelText(/Phone Number/i), { target: { value: '9876543210' } });
    fireEvent.click(screen.getByRole('button', { name: /Create Student/i }));

    expect(screen.getByRole('alert')).toHaveTextContent(/School students require a primary guardian/i);
    expect(createSpy).not.toHaveBeenCalled();
  });

  it('4. TuitionEnrollmentsPage renders active enrollments', async () => {
    vi.spyOn(tuitionService, 'getStudents').mockResolvedValue({ success: true, data: { items: [], totalCount: 0, page: 1, pageSize: 100 }, message: null, errors: null });
    vi.spyOn(tuitionService, 'getCourses').mockResolvedValue({ success: true, data: { items: [], totalCount: 0, page: 1, pageSize: 100 }, message: null, errors: null });
    vi.spyOn(tuitionService, 'getBatches').mockResolvedValue({ success: true, data: { items: [], totalCount: 0, page: 1, pageSize: 100 }, message: null, errors: null });
    vi.spyOn(tuitionService, 'getEnrollments').mockResolvedValue({
      success: true,
      data: {
        items: [
          {
            id: 'en1',
            studentId: 's1',
            admissionNumber: 'ADM-001',
            studentName: 'Arun',
            courseId: 'c1',
            courseName: 'NEET Foundation',
            batchId: 'b1',
            batchName: 'NEET Evening',
            feePlanId: null,
            enrollmentDate: '2026-12-08',
            startDate: '2026-12-08',
            endDate: null,
            enrollmentStatus: TuitionEnrollmentStatus.Active,
          },
        ],
        totalCount: 1,
        page: 1,
        pageSize: 10,
      },
      message: null,
      errors: null,
    });

    renderWithProviders(<TuitionEnrollmentsPage />);

    await waitFor(() => {
      expect(screen.getByText('Arun')).toBeInTheDocument();
      expect(screen.getByText(/NEET Foundation/i)).toBeInTheDocument();
    });
  });
});
