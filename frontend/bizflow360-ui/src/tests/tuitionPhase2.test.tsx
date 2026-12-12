import React from 'react';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { MemoryRouter, Routes, Route } from 'react-router-dom';
import { ThemeProvider } from '../context/ThemeContext';
import { ToastProvider } from '../context/ToastContext';
import { AuthProvider } from '../context/AuthContext';
import { TuitionAttendancePage } from '../pages/tuition/TuitionAttendancePage';
import { TuitionStudentDetailPage } from '../pages/tuition/TuitionStudentDetailPage';
import { tuitionService } from '../api/services/tuitionService';
import { TuitionSessionStatus } from '../api/types/tuition';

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

describe('Tuition Centre Phase 2 Attendance & Student Edit', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it('1. TuitionAttendancePage loads sessions and records batch attendance using API-driven statuses', async () => {
    vi.spyOn(tuitionService, 'getBatches').mockResolvedValue({
      success: true,
      data: { items: [], totalCount: 0, page: 1, pageSize: 100 },
      message: null,
      errors: null,
    });
    vi.spyOn(tuitionService, 'getTeachers').mockResolvedValue({
      success: true,
      data: { items: [], totalCount: 0, page: 1, pageSize: 100 },
      message: null,
      errors: null,
    });
    vi.spyOn(tuitionService, 'getMasters').mockImplementation(async (masterType) => {
      if (masterType === 'attendance-statuses') {
        return {
          success: true,
          data: [
            { id: 'att-p', name: 'Present', code: 'P', displayOrder: 1, status: true, countsAsPresent: true },
            { id: 'att-a', name: 'Absent', code: 'A', displayOrder: 2, status: true, countsAsPresent: false },
          ],
          message: null,
          errors: null,
        };
      }
      return { success: true, data: [], message: null, errors: null };
    });
    vi.spyOn(tuitionService, 'getSessions').mockResolvedValue({
      success: true,
      data: {
        items: [
          {
            id: 'ses-1',
            batchId: 'b1',
            batchName: 'NEET Batch A',
            subjectId: null,
            subjectName: 'Physics',
            teacherId: null,
            teacherName: null,
            sessionDate: '2026-12-09',
            startTime: '09:00:00',
            endTime: '10:30:00',
            topic: 'Optics',
            notes: null,
            sessionStatus: TuitionSessionStatus.Scheduled,
            recordedCount: 0,
          },
        ],
        totalCount: 1,
        page: 1,
        pageSize: 10,
      },
      message: null,
      errors: null,
    });
    vi.spyOn(tuitionService, 'getDailyAttendanceReport').mockResolvedValue({ success: true, data: [], message: null, errors: null });
    vi.spyOn(tuitionService, 'getLowAttendanceReport').mockResolvedValue({ success: true, data: [], message: null, errors: null });

    vi.spyOn(tuitionService, 'getSessionAttendance').mockResolvedValue({
      success: true,
      data: [
        {
          attendanceId: null,
          enrollmentId: 'en-1',
          studentId: 's-1',
          admissionNumber: 'ADM-001',
          studentName: 'Arun Kumar',
          attendanceStatusId: null,
          attendanceStatusName: null,
          countsAsPresent: null,
          remarks: null,
          recordedAtUtc: null,
          auditHistory: [],
        },
      ],
      message: null,
      errors: null,
    });
    const recordSpy = vi.spyOn(tuitionService, 'recordSessionAttendance').mockResolvedValue({
      success: true,
      data: [],
      message: null,
      errors: null,
    });

    renderWithProviders(<TuitionAttendancePage />);

    await waitFor(() => {
      expect(screen.getByText('NEET Batch A')).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole('button', { name: /^Attendance$/i }));

    await waitFor(() => {
      expect(screen.getByText('Arun Kumar')).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole('button', { name: /Save Attendance/i }));
    await waitFor(() => {
      expect(recordSpy).toHaveBeenCalledWith('ses-1', [
        { enrollmentId: 'en-1', attendanceStatusId: 'att-p', remarks: null },
      ]);
    });
  });

  it('2. TuitionStudentDetailPage supports inline Edit Profile and live Attendance tab', async () => {
    vi.spyOn(tuitionService, 'getStudentById').mockResolvedValue({
      success: true,
      data: {
        id: 's1',
        admissionNumber: 'ADM-101',
        studentName: 'Arun Kumar',
        dateOfBirth: null,
        gender: null,
        phoneNumber: '9876543210',
        email: null,
        address: null,
        studentTypeId: 'st-1',
        studentTypeName: 'Competitive',
        requiresGuardian: false,
        classId: null,
        className: null,
        schoolOrCollegeName: null,
        admissionDate: '2026-12-01',
        status: true,
        createdAtUtc: '2026-12-01T10:00:00Z',
        guardians: [],
        enrollments: [],
      },
      message: null,
      errors: null,
    });
    vi.spyOn(tuitionService, 'getMasters').mockImplementation(async (masterType) => {
      if (masterType === 'student-types') {
        return { success: true, data: [{ id: 'st-1', name: 'Competitive', code: 'CMP', displayOrder: 1, status: true }], message: null, errors: null };
      }
      return { success: true, data: [], message: null, errors: null };
    });
    vi.spyOn(tuitionService, 'getCourses').mockResolvedValue({ success: true, data: { items: [], totalCount: 0, page: 1, pageSize: 100 }, message: null, errors: null });
    vi.spyOn(tuitionService, 'getBatches').mockResolvedValue({ success: true, data: { items: [], totalCount: 0, page: 1, pageSize: 100 }, message: null, errors: null });
    vi.spyOn(tuitionService, 'getInvoices').mockResolvedValue({ success: true, data: { items: [], totalCount: 0, page: 1, pageSize: 50 }, message: null, errors: null });
    vi.spyOn(tuitionService, 'getPayments').mockResolvedValue({ success: true, data: { items: [], totalCount: 0, page: 1, pageSize: 50 }, message: null, errors: null });
    vi.spyOn(tuitionService, 'getStudentResults').mockResolvedValue({ success: true, data: [], message: null, errors: null });
    vi.spyOn(tuitionService, 'getStudentAttendance').mockResolvedValue({
      success: true,
      data: {
        studentId: 's1',
        totalSessions: 4,
        presentCount: 3,
        absentCount: 1,
        attendancePercentage: 75,
        isLowAttendance: false,
        records: [],
      },
      message: null,
      errors: null,
    });

    const updateSpy = vi.spyOn(tuitionService, 'updateStudent').mockResolvedValue({
      success: true,
      data: {
        id: 's1',
        admissionNumber: 'ADM-101',
        studentName: 'Arun K.',
        dateOfBirth: null,
        gender: null,
        phoneNumber: '9876543210',
        email: null,
        address: null,
        studentTypeId: 'st-1',
        studentTypeName: 'Competitive',
        requiresGuardian: false,
        classId: null,
        className: null,
        schoolOrCollegeName: null,
        admissionDate: '2026-12-01',
        status: true,
        createdAtUtc: '2026-12-01T10:00:00Z',
        guardians: [],
        enrollments: [],
      },
      message: null,
      errors: null,
    });

    renderWithProviders(
      <Routes>
        <Route path="/tuition/students/:id" element={<TuitionStudentDetailPage />} />
      </Routes>,
      ['/tuition/students/s1']
    );

    await waitFor(() => {
      expect(screen.getByText('Arun Kumar')).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole('button', { name: /Edit Profile/i }));
    fireEvent.change(screen.getByLabelText(/Student Name/i), { target: { value: 'Arun K.' } });
    fireEvent.click(screen.getByRole('button', { name: /Save Changes/i }));

    await waitFor(() => {
      expect(updateSpy).toHaveBeenCalled();
      expect(screen.getByText('Arun K.')).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole('tab', { name: /Attendance/i }));
    expect(screen.getByText(/Present: 3\/4 \(75%\)/i)).toBeInTheDocument();
  });
});
