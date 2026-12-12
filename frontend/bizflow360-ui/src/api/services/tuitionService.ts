import apiClient from '../apiClient';
import type { ApiResponse } from '../types';
import type {
  AttachGuardianInput,
  AttendanceEntryInput,
  ChangeEnrollmentStatusRequest,
  CreateBatchSessionRequest,
  CreateEnrollmentRequest,
  CreateExamRequest,
  CreateStudentRequest,
  GenerateConsolidatedMonthlyInvoiceRequest,
  RecordTuitionPaymentRequest,
  SaveBatchRequest,
  SaveCourseRequest,
  SaveFeePlanRequest,
  SaveGuardianRequest,
  SaveTeacherRequest,
  SaveTuitionMasterRequest,
  TuitionAttendanceRecordDto,
  TuitionBatchAttendanceReportDto,
  TuitionBatchDto,
  TuitionBatchSessionDto,
  TuitionBranchDto,
  TuitionCollectionSummaryDto,
  TuitionCourseDto,
  TuitionCourseEnrollmentMetric,
  TuitionDashboardDto,
  TuitionEnrollmentDto,
  TuitionEnrollmentStatus,
  TuitionExamDto,
  TuitionExamPerformanceReportDto,
  TuitionExamResultDto,
  TuitionFeePlanDto,
  TuitionGuardianDto,
  TuitionInvoiceDto,
  TuitionInvoiceStatus,
  TuitionLowAttendanceStudentDto,
  TuitionMasterDto,
  TuitionMasterType,
  TuitionOutstandingInvoiceReportDto,
  TuitionPagedResult,
  TuitionPaymentDto,
  TuitionPaymentStatus,
  TuitionSessionStatus,
  TuitionStudentAttendanceSummaryDto,
  TuitionStudentDetailDto,
  TuitionStudentSummaryDto,
  TuitionTeacherDto,
  UpdateStudentRequest,
} from '../types/tuition';

export const tuitionService = {
  async getBranches(signal?: AbortSignal): Promise<ApiResponse<TuitionBranchDto[]>> {
    const res = await apiClient.get<ApiResponse<TuitionBranchDto[]>>('/tuition/branches', { signal });
    return res.data;
  },

  async seedDefaultMasters(): Promise<ApiResponse<unknown>> {
    const res = await apiClient.post<ApiResponse<unknown>>('/tuition/masters/seed-defaults');
    return res.data;
  },

  async getMasters(
    masterType: TuitionMasterType,
    params?: { includeInactive?: boolean; search?: string },
    signal?: AbortSignal
  ): Promise<ApiResponse<TuitionMasterDto[]>> {
    const res = await apiClient.get<ApiResponse<TuitionMasterDto[]>>(`/tuition/masters/${masterType}`, {
      params: {
        includeInactive: params?.includeInactive ?? false,
        search: params?.search || undefined,
      },
      signal,
    });
    return res.data;
  },

  async createMaster(masterType: TuitionMasterType, payload: SaveTuitionMasterRequest): Promise<ApiResponse<TuitionMasterDto>> {
    const res = await apiClient.post<ApiResponse<TuitionMasterDto>>(`/tuition/masters/${masterType}`, payload);
    return res.data;
  },

  async updateMaster(masterType: TuitionMasterType, id: string, payload: SaveTuitionMasterRequest): Promise<ApiResponse<TuitionMasterDto>> {
    const res = await apiClient.put<ApiResponse<TuitionMasterDto>>(`/tuition/masters/${masterType}/${id}`, payload);
    return res.data;
  },

  async softDeleteMaster(masterType: TuitionMasterType, id: string): Promise<ApiResponse<unknown>> {
    const res = await apiClient.delete<ApiResponse<unknown>>(`/tuition/masters/${masterType}/${id}`);
    return res.data;
  },

  async restoreMaster(masterType: TuitionMasterType, id: string): Promise<ApiResponse<TuitionMasterDto>> {
    const res = await apiClient.post<ApiResponse<TuitionMasterDto>>(`/tuition/masters/${masterType}/${id}/restore`);
    return res.data;
  },

  // Students
  async getStudents(
    params?: {
      includeInactive?: boolean;
      search?: string;
      studentTypeId?: string;
      classId?: string;
      courseId?: string;
      batchId?: string;
      academicYearId?: string;
      sortBy?: string;
      page?: number;
      pageSize?: number;
    },
    signal?: AbortSignal
  ): Promise<ApiResponse<TuitionPagedResult<TuitionStudentSummaryDto>>> {
    const res = await apiClient.get<ApiResponse<TuitionPagedResult<TuitionStudentSummaryDto>>>('/tuition/students', {
      params: {
        includeInactive: params?.includeInactive ?? false,
        search: params?.search || undefined,
        studentTypeId: params?.studentTypeId || undefined,
        classId: params?.classId || undefined,
        courseId: params?.courseId || undefined,
        batchId: params?.batchId || undefined,
        academicYearId: params?.academicYearId || undefined,
        sortBy: params?.sortBy || undefined,
        page: params?.page ?? 1,
        pageSize: params?.pageSize ?? 20,
      },
      signal,
    });
    return res.data;
  },

  async getStudentById(id: string, signal?: AbortSignal): Promise<ApiResponse<TuitionStudentDetailDto>> {
    const res = await apiClient.get<ApiResponse<TuitionStudentDetailDto>>(`/tuition/students/${id}`, { signal });
    return res.data;
  },

  async createStudent(payload: CreateStudentRequest): Promise<ApiResponse<TuitionStudentDetailDto>> {
    const res = await apiClient.post<ApiResponse<TuitionStudentDetailDto>>('/tuition/students', payload);
    return res.data;
  },

  async updateStudent(id: string, payload: UpdateStudentRequest): Promise<ApiResponse<TuitionStudentDetailDto>> {
    const res = await apiClient.put<ApiResponse<TuitionStudentDetailDto>>(`/tuition/students/${id}`, payload);
    return res.data;
  },

  async softDeleteStudent(id: string): Promise<ApiResponse<unknown>> {
    const res = await apiClient.delete<ApiResponse<unknown>>(`/tuition/students/${id}`);
    return res.data;
  },

  async restoreStudent(id: string): Promise<ApiResponse<TuitionStudentDetailDto>> {
    const res = await apiClient.post<ApiResponse<TuitionStudentDetailDto>>(`/tuition/students/${id}/restore`);
    return res.data;
  },

  async attachGuardian(studentId: string, payload: AttachGuardianInput): Promise<ApiResponse<TuitionStudentDetailDto>> {
    const res = await apiClient.post<ApiResponse<TuitionStudentDetailDto>>(`/tuition/students/${studentId}/guardians`, payload);
    return res.data;
  },

  async detachGuardian(studentId: string, guardianId: string): Promise<ApiResponse<TuitionStudentDetailDto>> {
    const res = await apiClient.delete<ApiResponse<TuitionStudentDetailDto>>(`/tuition/students/${studentId}/guardians/${guardianId}`);
    return res.data;
  },

  // Guardians
  async getGuardians(
    params?: { includeInactive?: boolean; search?: string; page?: number; pageSize?: number },
    signal?: AbortSignal
  ): Promise<ApiResponse<TuitionPagedResult<TuitionGuardianDto>>> {
    const res = await apiClient.get<ApiResponse<TuitionPagedResult<TuitionGuardianDto>>>('/tuition/guardians', {
      params: {
        includeInactive: params?.includeInactive ?? false,
        search: params?.search || undefined,
        page: params?.page ?? 1,
        pageSize: params?.pageSize ?? 20,
      },
      signal,
    });
    return res.data;
  },

  async createGuardian(payload: SaveGuardianRequest): Promise<ApiResponse<TuitionGuardianDto>> {
    const res = await apiClient.post<ApiResponse<TuitionGuardianDto>>('/tuition/guardians', payload);
    return res.data;
  },

  async updateGuardian(id: string, payload: SaveGuardianRequest): Promise<ApiResponse<TuitionGuardianDto>> {
    const res = await apiClient.put<ApiResponse<TuitionGuardianDto>>(`/tuition/guardians/${id}`, payload);
    return res.data;
  },

  async softDeleteGuardian(id: string): Promise<ApiResponse<unknown>> {
    const res = await apiClient.delete<ApiResponse<unknown>>(`/tuition/guardians/${id}`);
    return res.data;
  },

  async restoreGuardian(id: string): Promise<ApiResponse<TuitionGuardianDto>> {
    const res = await apiClient.post<ApiResponse<TuitionGuardianDto>>(`/tuition/guardians/${id}/restore`);
    return res.data;
  },

  // Courses
  async getCourses(
    params?: { includeInactive?: boolean; search?: string; categoryId?: string; page?: number; pageSize?: number },
    signal?: AbortSignal
  ): Promise<ApiResponse<TuitionPagedResult<TuitionCourseDto>>> {
    const res = await apiClient.get<ApiResponse<TuitionPagedResult<TuitionCourseDto>>>('/tuition/courses', {
      params: {
        includeInactive: params?.includeInactive ?? false,
        search: params?.search || undefined,
        categoryId: params?.categoryId || undefined,
        page: params?.page ?? 1,
        pageSize: params?.pageSize ?? 20,
      },
      signal,
    });
    return res.data;
  },

  async createCourse(payload: SaveCourseRequest): Promise<ApiResponse<TuitionCourseDto>> {
    const res = await apiClient.post<ApiResponse<TuitionCourseDto>>('/tuition/courses', payload);
    return res.data;
  },

  async updateCourse(id: string, payload: SaveCourseRequest): Promise<ApiResponse<TuitionCourseDto>> {
    const res = await apiClient.put<ApiResponse<TuitionCourseDto>>(`/tuition/courses/${id}`, payload);
    return res.data;
  },

  async softDeleteCourse(id: string): Promise<ApiResponse<unknown>> {
    const res = await apiClient.delete<ApiResponse<unknown>>(`/tuition/courses/${id}`);
    return res.data;
  },

  async restoreCourse(id: string): Promise<ApiResponse<TuitionCourseDto>> {
    const res = await apiClient.post<ApiResponse<TuitionCourseDto>>(`/tuition/courses/${id}/restore`);
    return res.data;
  },

  // Teachers
  async getTeachers(
    params?: { includeInactive?: boolean; search?: string; page?: number; pageSize?: number },
    signal?: AbortSignal
  ): Promise<ApiResponse<TuitionPagedResult<TuitionTeacherDto>>> {
    const res = await apiClient.get<ApiResponse<TuitionPagedResult<TuitionTeacherDto>>>('/tuition/teachers', {
      params: {
        includeInactive: params?.includeInactive ?? false,
        search: params?.search || undefined,
        page: params?.page ?? 1,
        pageSize: params?.pageSize ?? 20,
      },
      signal,
    });
    return res.data;
  },

  async createTeacher(payload: SaveTeacherRequest): Promise<ApiResponse<TuitionTeacherDto>> {
    const res = await apiClient.post<ApiResponse<TuitionTeacherDto>>('/tuition/teachers', payload);
    return res.data;
  },

  async updateTeacher(id: string, payload: SaveTeacherRequest): Promise<ApiResponse<TuitionTeacherDto>> {
    const res = await apiClient.put<ApiResponse<TuitionTeacherDto>>(`/tuition/teachers/${id}`, payload);
    return res.data;
  },

  async softDeleteTeacher(id: string): Promise<ApiResponse<unknown>> {
    const res = await apiClient.delete<ApiResponse<unknown>>(`/tuition/teachers/${id}`);
    return res.data;
  },

  async restoreTeacher(id: string): Promise<ApiResponse<TuitionTeacherDto>> {
    const res = await apiClient.post<ApiResponse<TuitionTeacherDto>>(`/tuition/teachers/${id}/restore`);
    return res.data;
  },

  // Batches
  async getBatches(
    params?: { includeInactive?: boolean; search?: string; courseId?: string; academicYearId?: string; page?: number; pageSize?: number },
    signal?: AbortSignal
  ): Promise<ApiResponse<TuitionPagedResult<TuitionBatchDto>>> {
    const res = await apiClient.get<ApiResponse<TuitionPagedResult<TuitionBatchDto>>>('/tuition/batches', {
      params: {
        includeInactive: params?.includeInactive ?? false,
        search: params?.search || undefined,
        courseId: params?.courseId || undefined,
        academicYearId: params?.academicYearId || undefined,
        page: params?.page ?? 1,
        pageSize: params?.pageSize ?? 20,
      },
      signal,
    });
    return res.data;
  },

  async createBatch(payload: SaveBatchRequest): Promise<ApiResponse<TuitionBatchDto>> {
    const res = await apiClient.post<ApiResponse<TuitionBatchDto>>('/tuition/batches', payload);
    return res.data;
  },

  async updateBatch(id: string, payload: SaveBatchRequest): Promise<ApiResponse<TuitionBatchDto>> {
    const res = await apiClient.put<ApiResponse<TuitionBatchDto>>(`/tuition/batches/${id}`, payload);
    return res.data;
  },

  async softDeleteBatch(id: string): Promise<ApiResponse<unknown>> {
    const res = await apiClient.delete<ApiResponse<unknown>>(`/tuition/batches/${id}`);
    return res.data;
  },

  async restoreBatch(id: string): Promise<ApiResponse<TuitionBatchDto>> {
    const res = await apiClient.post<ApiResponse<TuitionBatchDto>>(`/tuition/batches/${id}/restore`);
    return res.data;
  },

  // Enrollments
  async getEnrollments(
    params?: { studentId?: string; courseId?: string; batchId?: string; enrollmentStatus?: TuitionEnrollmentStatus | ''; page?: number; pageSize?: number },
    signal?: AbortSignal
  ): Promise<ApiResponse<TuitionPagedResult<TuitionEnrollmentDto>>> {
    const res = await apiClient.get<ApiResponse<TuitionPagedResult<TuitionEnrollmentDto>>>('/tuition/enrollments', {
      params: {
        studentId: params?.studentId || undefined,
        courseId: params?.courseId || undefined,
        batchId: params?.batchId || undefined,
        enrollmentStatus: params?.enrollmentStatus || undefined,
        page: params?.page ?? 1,
        pageSize: params?.pageSize ?? 20,
      },
      signal,
    });
    return res.data;
  },

  async createEnrollment(payload: CreateEnrollmentRequest): Promise<ApiResponse<TuitionEnrollmentDto>> {
    const res = await apiClient.post<ApiResponse<TuitionEnrollmentDto>>('/tuition/enrollments', payload);
    return res.data;
  },

  async changeEnrollmentStatus(id: string, payload: ChangeEnrollmentStatusRequest): Promise<ApiResponse<TuitionEnrollmentDto>> {
    const res = await apiClient.patch<ApiResponse<TuitionEnrollmentDto>>(`/tuition/enrollments/${id}/status`, payload);
    return res.data;
  },

  // Phase 2: Sessions & Attendance
  async getSessions(
    params?: { batchId?: string; fromDate?: string; toDate?: string; sessionStatus?: TuitionSessionStatus | ''; page?: number; pageSize?: number },
    signal?: AbortSignal
  ): Promise<ApiResponse<TuitionPagedResult<TuitionBatchSessionDto>>> {
    const res = await apiClient.get<ApiResponse<TuitionPagedResult<TuitionBatchSessionDto>>>('/tuition/sessions', {
      params: {
        batchId: params?.batchId || undefined,
        fromDate: params?.fromDate || undefined,
        toDate: params?.toDate || undefined,
        sessionStatus: params?.sessionStatus || undefined,
        page: params?.page ?? 1,
        pageSize: params?.pageSize ?? 20,
      },
      signal,
    });
    return res.data;
  },

  async createSession(payload: CreateBatchSessionRequest): Promise<ApiResponse<TuitionBatchSessionDto>> {
    const res = await apiClient.post<ApiResponse<TuitionBatchSessionDto>>('/tuition/sessions', payload);
    return res.data;
  },

  async changeSessionStatus(id: string, payload: { status: TuitionSessionStatus; notes?: string | null }): Promise<ApiResponse<TuitionBatchSessionDto>> {
    const res = await apiClient.patch<ApiResponse<TuitionBatchSessionDto>>(`/tuition/sessions/${id}/status`, payload);
    return res.data;
  },

  async getSessionAttendance(sessionId: string, signal?: AbortSignal): Promise<ApiResponse<TuitionAttendanceRecordDto[]>> {
    const res = await apiClient.get<ApiResponse<TuitionAttendanceRecordDto[]>>(`/tuition/sessions/${sessionId}/attendance`, { signal });
    return res.data;
  },

  async recordSessionAttendance(sessionId: string, entries: AttendanceEntryInput[]): Promise<ApiResponse<TuitionAttendanceRecordDto[]>> {
    const res = await apiClient.post<ApiResponse<TuitionAttendanceRecordDto[]>>(`/tuition/sessions/${sessionId}/attendance`, { entries });
    return res.data;
  },

  async getStudentAttendance(
    studentId: string,
    params?: { fromDate?: string; toDate?: string; threshold?: number },
    signal?: AbortSignal
  ): Promise<ApiResponse<TuitionStudentAttendanceSummaryDto>> {
    const res = await apiClient.get<ApiResponse<TuitionStudentAttendanceSummaryDto>>(`/tuition/students/${studentId}/attendance`, {
      params,
      signal,
    });
    return res.data;
  },

  async getDailyAttendanceReport(date: string, batchId?: string, signal?: AbortSignal): Promise<ApiResponse<TuitionBatchAttendanceReportDto[]>> {
    const res = await apiClient.get<ApiResponse<TuitionBatchAttendanceReportDto[]>>('/tuition/reports/attendance/daily', {
      params: { date, batchId: batchId || undefined },
      signal,
    });
    return res.data;
  },

  async getMonthlyAttendanceReport(year: number, month: number, batchId?: string, signal?: AbortSignal): Promise<ApiResponse<TuitionBatchAttendanceReportDto[]>> {
    const res = await apiClient.get<ApiResponse<TuitionBatchAttendanceReportDto[]>>('/tuition/reports/attendance/monthly', {
      params: { year, month, batchId: batchId || undefined },
      signal,
    });
    return res.data;
  },

  async getLowAttendanceReport(fromDate: string, toDate: string, batchId?: string, threshold = 75, signal?: AbortSignal): Promise<ApiResponse<TuitionLowAttendanceStudentDto[]>> {
    const res = await apiClient.get<ApiResponse<TuitionLowAttendanceStudentDto[]>>('/tuition/reports/attendance/low-attendance', {
      params: { fromDate, toDate, batchId: batchId || undefined, threshold },
      signal,
    });
    return res.data;
  },

  // Phase 3: Fee Plans, Invoices, Payments & Allocations
  async getFeePlans(params?: { includeInactive?: boolean; courseId?: string; batchId?: string; page?: number; pageSize?: number }, signal?: AbortSignal): Promise<ApiResponse<TuitionPagedResult<TuitionFeePlanDto>>> {
    const res = await apiClient.get<ApiResponse<TuitionPagedResult<TuitionFeePlanDto>>>('/tuition/fee-plans', {
      params: {
        includeInactive: params?.includeInactive ?? false,
        courseId: params?.courseId || undefined,
        batchId: params?.batchId || undefined,
        page: params?.page ?? 1,
        pageSize: params?.pageSize ?? 20,
      },
      signal,
    });
    return res.data;
  },

  async createFeePlan(payload: SaveFeePlanRequest): Promise<ApiResponse<TuitionFeePlanDto>> {
    const res = await apiClient.post<ApiResponse<TuitionFeePlanDto>>('/tuition/fee-plans', payload);
    return res.data;
  },

  async softDeleteFeePlan(id: string): Promise<ApiResponse<unknown>> {
    const res = await apiClient.delete<ApiResponse<unknown>>(`/tuition/fee-plans/${id}`);
    return res.data;
  },

  async restoreFeePlan(id: string): Promise<ApiResponse<TuitionFeePlanDto>> {
    const res = await apiClient.post<ApiResponse<TuitionFeePlanDto>>(`/tuition/fee-plans/${id}/restore`);
    return res.data;
  },

  async getInvoices(params?: { studentId?: string; status?: TuitionInvoiceStatus | ''; billingMonth?: string; overdueOnly?: boolean; page?: number; pageSize?: number }, signal?: AbortSignal): Promise<ApiResponse<TuitionPagedResult<TuitionInvoiceDto>>> {
    const res = await apiClient.get<ApiResponse<TuitionPagedResult<TuitionInvoiceDto>>>('/tuition/invoices', {
      params: {
        studentId: params?.studentId || undefined,
        status: params?.status || undefined,
        billingMonth: params?.billingMonth || undefined,
        overdueOnly: params?.overdueOnly ?? false,
        page: params?.page ?? 1,
        pageSize: params?.pageSize ?? 20,
      },
      signal,
    });
    return res.data;
  },

  async generateConsolidatedMonthlyInvoice(payload: GenerateConsolidatedMonthlyInvoiceRequest): Promise<ApiResponse<TuitionInvoiceDto>> {
    const res = await apiClient.post<ApiResponse<TuitionInvoiceDto>>('/tuition/invoices/consolidated-monthly', payload);
    return res.data;
  },

  async issueInvoice(id: string): Promise<ApiResponse<TuitionInvoiceDto>> {
    const res = await apiClient.post<ApiResponse<TuitionInvoiceDto>>(`/tuition/invoices/${id}/issue`);
    return res.data;
  },

  async cancelOrVoidInvoice(id: string, targetStatus: TuitionInvoiceStatus, reason?: string): Promise<ApiResponse<TuitionInvoiceDto>> {
    const res = await apiClient.post<ApiResponse<TuitionInvoiceDto>>(`/tuition/invoices/${id}/cancel`, { targetStatus, reason: reason || null });
    return res.data;
  },

  async getPayments(params?: { studentId?: string; status?: TuitionPaymentStatus | ''; page?: number; pageSize?: number }, signal?: AbortSignal): Promise<ApiResponse<TuitionPagedResult<TuitionPaymentDto>>> {
    const res = await apiClient.get<ApiResponse<TuitionPagedResult<TuitionPaymentDto>>>('/tuition/payments', {
      params: {
        studentId: params?.studentId || undefined,
        status: params?.status || undefined,
        page: params?.page ?? 1,
        pageSize: params?.pageSize ?? 20,
      },
      signal,
    });
    return res.data;
  },

  async recordPayment(payload: RecordTuitionPaymentRequest): Promise<ApiResponse<TuitionPaymentDto>> {
    const res = await apiClient.post<ApiResponse<TuitionPaymentDto>>('/tuition/payments', payload);
    return res.data;
  },

  async reversePayment(id: string, targetStatus: TuitionPaymentStatus, reason?: string): Promise<ApiResponse<TuitionPaymentDto>> {
    const res = await apiClient.post<ApiResponse<TuitionPaymentDto>>(`/tuition/payments/${id}/reverse`, { targetStatus, reason: reason || null });
    return res.data;
  },

  async getOutstandingReport(overdueOnly = false, signal?: AbortSignal): Promise<ApiResponse<TuitionOutstandingInvoiceReportDto[]>> {
    const res = await apiClient.get<ApiResponse<TuitionOutstandingInvoiceReportDto[]>>('/tuition/reports/fees/outstanding', {
      params: { overdueOnly },
      signal,
    });
    return res.data;
  },

  async getCollectionSummary(fromDate: string, toDate: string, signal?: AbortSignal): Promise<ApiResponse<TuitionCollectionSummaryDto>> {
    const res = await apiClient.get<ApiResponse<TuitionCollectionSummaryDto>>('/tuition/reports/fees/collections', {
      params: { fromDate, toDate },
      signal,
    });
    return res.data;
  },

  // Phase 4 & 5: Exams, Results, Dashboard & Reports
  async getExams(params?: { includeInactive?: boolean; batchId?: string; courseId?: string; page?: number; pageSize?: number }, signal?: AbortSignal): Promise<ApiResponse<TuitionPagedResult<TuitionExamDto>>> {
    const res = await apiClient.get<ApiResponse<TuitionPagedResult<TuitionExamDto>>>('/tuition/exams', {
      params: {
        includeInactive: params?.includeInactive ?? false,
        batchId: params?.batchId || undefined,
        courseId: params?.courseId || undefined,
        page: params?.page ?? 1,
        pageSize: params?.pageSize ?? 20,
      },
      signal,
    });
    return res.data;
  },

  async createExam(payload: CreateExamRequest): Promise<ApiResponse<TuitionExamDto>> {
    const res = await apiClient.post<ApiResponse<TuitionExamDto>>('/tuition/exams', payload);
    return res.data;
  },

  async softDeleteExam(id: string): Promise<ApiResponse<unknown>> {
    const res = await apiClient.delete<ApiResponse<unknown>>(`/tuition/exams/${id}`);
    return res.data;
  },

  async restoreExam(id: string): Promise<ApiResponse<TuitionExamDto>> {
    const res = await apiClient.post<ApiResponse<TuitionExamDto>>(`/tuition/exams/${id}/restore`);
    return res.data;
  },

  async getExamResults(examId: string, signal?: AbortSignal): Promise<ApiResponse<TuitionExamPerformanceReportDto>> {
    const res = await apiClient.get<ApiResponse<TuitionExamPerformanceReportDto>>(`/tuition/exams/${examId}/results`, { signal });
    return res.data;
  },

  async recordExamResults(examId: string, results: Array<{ studentId: string; enrollmentId?: string | null; marksObtained: number; remarks?: string | null }>): Promise<ApiResponse<TuitionExamPerformanceReportDto>> {
    const res = await apiClient.post<ApiResponse<TuitionExamPerformanceReportDto>>(`/tuition/exams/${examId}/results`, { results });
    return res.data;
  },

  async getStudentResults(studentId: string, signal?: AbortSignal): Promise<ApiResponse<TuitionExamResultDto[]>> {
    const res = await apiClient.get<ApiResponse<TuitionExamResultDto[]>>(`/tuition/students/${studentId}/results`, { signal });
    return res.data;
  },

  async getDashboard(params?: { branchId?: string; academicYearId?: string; asOfDate?: string }, signal?: AbortSignal): Promise<ApiResponse<TuitionDashboardDto>> {
    const res = await apiClient.get<ApiResponse<TuitionDashboardDto>>('/tuition/dashboard', {
      params: {
        branchId: params?.branchId || undefined,
        academicYearId: params?.academicYearId || undefined,
        asOfDate: params?.asOfDate || undefined,
      },
      signal,
    });
    return res.data;
  },

  async getEnrollmentSummary(signal?: AbortSignal): Promise<ApiResponse<TuitionCourseEnrollmentMetric[]>> {
    const res = await apiClient.get<ApiResponse<TuitionCourseEnrollmentMetric[]>>('/tuition/reports/enrollments/summary', { signal });
    return res.data;
  },

  async getInstituteProfile(signal?: AbortSignal): Promise<ApiResponse<import('../types/tuition').TuitionInstituteProfileDto>> {
    const res = await apiClient.get<ApiResponse<import('../types/tuition').TuitionInstituteProfileDto>>('/tuition/institute-profile', { signal });
    return res.data;
  },

  async saveInstituteProfile(payload: Omit<import('../types/tuition').TuitionInstituteProfileDto, 'id'>): Promise<ApiResponse<import('../types/tuition').TuitionInstituteProfileDto>> {
    const res = await apiClient.put<ApiResponse<import('../types/tuition').TuitionInstituteProfileDto>>('/tuition/institute-profile', payload);
    return res.data;
  },

  async getNotices(includeInactive = false, signal?: AbortSignal): Promise<ApiResponse<import('../types/tuition').TuitionNoticeDto[]>> {
    const res = await apiClient.get<ApiResponse<import('../types/tuition').TuitionNoticeDto[]>>('/tuition/notices', { params: { includeInactive }, signal });
    return res.data;
  },

  async createNotice(payload: { title: string; message: string; noticeType: string; targetBatchId?: string | null; targetClassId?: string | null; startDate: string; expiryDate?: string | null }): Promise<ApiResponse<import('../types/tuition').TuitionNoticeDto>> {
    const res = await apiClient.post<ApiResponse<import('../types/tuition').TuitionNoticeDto>>('/tuition/notices', payload);
    return res.data;
  },

  async deactivateNotice(id: string): Promise<ApiResponse<unknown>> {
    const res = await apiClient.delete<ApiResponse<unknown>>(`/tuition/notices/${id}`);
    return res.data;
  },

  async restoreNotice(id: string): Promise<ApiResponse<import('../types/tuition').TuitionNoticeDto>> {
    const res = await apiClient.post<ApiResponse<import('../types/tuition').TuitionNoticeDto>>(`/tuition/notices/${id}/restore`);
    return res.data;
  },

  async downloadPaymentReceiptPdf(paymentId: string): Promise<Blob> {
    const res = await apiClient.get<Blob>(`/tuition/payments/${paymentId}/receipt/pdf`, { responseType: 'blob' });
    return res.data;
  },

  async logCommunication(payload: { studentId?: string | null; batchId?: string | null; recipientName: string; recipientPhone: string; channel: string; category: string; messagePreview: string; referenceId?: string | null }): Promise<ApiResponse<unknown>> {
    const res = await apiClient.post<ApiResponse<unknown>>('/tuition/communications', payload);
    return res.data;
  },

  async getAbsentAlerts(sessionId: string, signal?: AbortSignal): Promise<ApiResponse<import('../types/tuition').TuitionAbsentAlertDto[]>> {
    const res = await apiClient.get<ApiResponse<import('../types/tuition').TuitionAbsentAlertDto[]>>(`/tuition/sessions/${sessionId}/absent-alerts`, { signal });
    return res.data;
  },

  async getCourseRevenueReport(signal?: AbortSignal): Promise<ApiResponse<import('../types/tuition').TuitionCourseRevenueRowDto[]>> {
    const res = await apiClient.get<ApiResponse<import('../types/tuition').TuitionCourseRevenueRowDto[]>>('/tuition/reports/course-revenue', { signal });
    return res.data;
  },

  async getPartialPaymentsReport(signal?: AbortSignal): Promise<ApiResponse<import('../types/tuition').TuitionPartialPaymentInvoiceDto[]>> {
    const res = await apiClient.get<ApiResponse<import('../types/tuition').TuitionPartialPaymentInvoiceDto[]>>('/tuition/reports/partial-payments', { signal });
    return res.data;
  },

  async exportReport(format: 'pdf' | 'excel', reportType: string): Promise<Blob> {
    const res = await apiClient.get<Blob>(`/tuition/reports/export/${format}`, { params: { reportType }, responseType: 'blob' });
    return res.data;
  },

  async getBatchTransfers(studentId?: string) {
    const res = await apiClient.get<ApiResponse<Array<{ id: string; enrollmentId: string; studentId: string; fromBatchId: string; toBatchId: string; effectiveDate: string; reason: string; transferredAtUtc: string }>>>(
      `/tuition/batch-transfers${studentId ? `?studentId=${studentId}` : ''}`
    );
    return res.data;
  },

  async transferBatch(payload: { enrollmentId: string; toBatchId: string; effectiveDate: string; reason: string }) {
    const res = await apiClient.post<ApiResponse<unknown>>('/tuition/batch-transfers', payload);
    return res.data;
  },

  async getScholarships(includeInactive = false) {
    const res = await apiClient.get<ApiResponse<Array<{ id: string; code: string; name: string; discountType: string; discountValue: number; criteria?: string | null; status: boolean }>>>(
      `/tuition/scholarships?includeInactive=${includeInactive}`
    );
    return res.data;
  },

  async createScholarship(payload: { code: string; name: string; discountType: string; discountValue: number; criteria?: string }) {
    const res = await apiClient.post<ApiResponse<unknown>>('/tuition/scholarships', payload);
    return res.data;
  },

  async getExamTimetable() {
    const res = await apiClient.get<ApiResponse<Array<{ examId: string; examName: string; examDate: string; courseName: string; batchName?: string | null; subjectName?: string | null; maxMarks: number; passMarks: number }>>>(
      '/tuition/exams/timetable'
    );
    return res.data;
  },

  async getStudentProgress(studentId: string) {
    const res = await apiClient.get<ApiResponse<Array<{ examId: string; examName: string; examDate: string; marksObtained: number; maxMarks: number; percentage: number; gradeName?: string | null; isPassed: boolean }>>>(
      `/tuition/students/${studentId}/progress`
    );
    return res.data;
  },

  async getTeacherBatches(teacherId: string) {
    const res = await apiClient.get<ApiResponse<Array<{ batchId: string; batchCode: string; batchName: string; scheduleDescription?: string | null }>>>(
      `/tuition/teachers/${teacherId}/batches`
    );
    return res.data;
  },
};

export default tuitionService;
