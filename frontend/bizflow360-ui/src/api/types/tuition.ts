export const TuitionEnrollmentStatus = {
  Active: 1,
  Completed: 2,
  Dropped: 3,
  Suspended: 4,
} as const;

export type TuitionEnrollmentStatus =
  (typeof TuitionEnrollmentStatus)[keyof typeof TuitionEnrollmentStatus];

export type TuitionMasterType =
  | 'course-categories'
  | 'course-levels'
  | 'classes'
  | 'academic-years'
  | 'batch-types'
  | 'fee-types'
  | 'payment-methods'
  | 'exam-types'
  | 'grade-scales'
  | 'guardian-relationships'
  | 'student-types'
  | 'attendance-statuses'
  | 'subjects';

export interface TuitionPagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface TuitionBranchDto {
  id: string;
  name: string;
  branchCode: string;
  isMainBranch: boolean;
}

export interface TuitionMasterDto {
  id: string;
  name: string;
  code: string | null;
  displayOrder: number;
  status: boolean;
  startDate?: string | null;
  endDate?: string | null;
  isCurrent?: boolean | null;
  minPercentage?: number | null;
  maxPercentage?: number | null;
  requiresGuardian?: boolean | null;
  countsAsPresent?: boolean | null;
}

export interface SaveTuitionMasterRequest {
  name: string;
  code?: string | null;
  displayOrder?: number;
  startDate?: string | null;
  endDate?: string | null;
  isCurrent?: boolean | null;
  minPercentage?: number | null;
  maxPercentage?: number | null;
  requiresGuardian?: boolean | null;
  countsAsPresent?: boolean | null;
}

export interface TuitionGuardianDto {
  id: string;
  fullName: string;
  phoneNumber: string;
  alternatePhone: string | null;
  email: string | null;
  address: string | null;
  occupation: string | null;
  status: boolean;
  createdAtUtc: string;
}

export interface SaveGuardianRequest {
  fullName: string;
  phoneNumber: string;
  alternatePhone?: string | null;
  email?: string | null;
  address?: string | null;
  occupation?: string | null;
}

export interface TuitionStudentGuardianDto {
  linkId: string;
  guardianId: string;
  guardianName: string;
  phoneNumber: string;
  relationshipId: string;
  relationshipName: string;
  isPrimaryContact: boolean;
  isEmergencyContact: boolean;
}

export interface AttachGuardianInput {
  existingGuardianId?: string | null;
  newGuardian?: SaveGuardianRequest | null;
  relationshipId: string;
  isPrimaryContact: boolean;
  isEmergencyContact: boolean;
}

export interface TuitionStudentSummaryDto {
  id: string;
  admissionNumber: string;
  studentName: string;
  dateOfBirth: string | null;
  gender: string | null;
  phoneNumber: string;
  alternatePhone?: string | null;
  emergencyContact?: string | null;
  email: string | null;
  studentTypeId: string;
  studentTypeName: string;
  requiresGuardian: boolean;
  classId: string | null;
  className: string | null;
  schoolOrCollegeName: string | null;
  admissionDate: string;
  notes?: string | null;
  status: boolean;
  createdAtUtc: string;
}

export interface TuitionEnrollmentDto {
  id: string;
  studentId: string;
  admissionNumber: string;
  studentName: string;
  courseId: string;
  courseName: string;
  batchId: string;
  batchName: string;
  feePlanId: string | null;
  enrollmentDate: string;
  startDate: string;
  endDate: string | null;
  enrollmentStatus: TuitionEnrollmentStatus;
}

export interface TuitionStudentDetailDto extends TuitionStudentSummaryDto {
  address: string | null;
  guardians: TuitionStudentGuardianDto[];
  enrollments: TuitionEnrollmentDto[];
}

export interface CreateStudentRequest {
  admissionNumber?: string | null;
  studentName: string;
  dateOfBirth?: string | null;
  gender?: string | null;
  phoneNumber: string;
  email?: string | null;
  address?: string | null;
  studentTypeId: string;
  schoolOrCollegeName?: string | null;
  classId?: string | null;
  admissionDate?: string | null;
  primaryGuardian?: AttachGuardianInput | null;
  alternatePhone?: string | null;
  emergencyContact?: string | null;
  notes?: string | null;
}

export interface UpdateStudentRequest {
  studentName: string;
  dateOfBirth?: string | null;
  gender?: string | null;
  phoneNumber: string;
  email?: string | null;
  address?: string | null;
  studentTypeId: string;
  schoolOrCollegeName?: string | null;
  classId?: string | null;
  admissionDate: string;
  alternatePhone?: string | null;
  emergencyContact?: string | null;
  notes?: string | null;
}

export interface TuitionCourseSubjectDto {
  subjectId: string;
  subjectName: string;
  subjectCode: string | null;
}

export interface TuitionCourseDto {
  id: string;
  courseCode: string;
  courseName: string;
  categoryId: string;
  categoryName: string;
  levelId: string;
  levelName: string;
  classId: string | null;
  className: string | null;
  description: string | null;
  defaultMonthlyFee: number;
  status: boolean;
  subjects: TuitionCourseSubjectDto[];
}

export interface SaveCourseRequest {
  courseCode: string;
  courseName: string;
  categoryId: string;
  levelId: string;
  classId?: string | null;
  description?: string | null;
  defaultMonthlyFee: number;
  subjectIds: string[];
}

export interface TuitionTeacherDto {
  id: string;
  teacherCode: string;
  fullName: string;
  phoneNumber: string;
  alternatePhone?: string | null;
  emergencyContact?: string | null;
  email: string | null;
  qualification: string | null;
  specialization: string | null;
  joiningDate: string;
  status: boolean;
}

export interface SaveTeacherRequest {
  teacherCode: string;
  fullName: string;
  phoneNumber: string;
  email?: string | null;
  qualification?: string | null;
  specialization?: string | null;
  joiningDate: string;
}

export interface TuitionBatchSubjectInput {
  subjectId: string;
  teacherId?: string | null;
}

export interface TuitionBatchSubjectDto {
  subjectId: string;
  subjectName: string;
  teacherId: string | null;
  teacherName: string | null;
}

export interface TuitionBatchDto {
  id: string;
  batchCode: string;
  batchName: string;
  courseId: string;
  courseName: string;
  academicYearId: string;
  academicYearName: string;
  batchTypeId: string;
  batchTypeName: string;
  primaryTeacherId: string | null;
  primaryTeacherName: string | null;
  branchId: string;
  branchName: string;
  startDate: string;
  endDate: string | null;
  scheduleSummary: string | null;
  maxCapacity: number;
  activeEnrollmentCount: number;
  status: boolean;
  subjects: TuitionBatchSubjectDto[];
}

export interface SaveBatchRequest {
  batchCode: string;
  batchName: string;
  courseId: string;
  academicYearId: string;
  batchTypeId: string;
  primaryTeacherId?: string | null;
  branchId: string;
  startDate: string;
  endDate?: string | null;
  scheduleSummary?: string | null;
  maxCapacity: number;
  subjects?: TuitionBatchSubjectInput[] | null;
}

export interface CreateEnrollmentRequest {
  studentId: string;
  courseId: string;
  batchId: string;
  feePlanId?: string | null;
  enrollmentDate?: string | null;
  startDate?: string | null;
  endDate?: string | null;
}

export interface ChangeEnrollmentStatusRequest {
  status: TuitionEnrollmentStatus;
  endDate?: string | null;
}

export const TuitionSessionStatus = {
  Scheduled: 1,
  Completed: 2,
  Cancelled: 3,
} as const;

export type TuitionSessionStatus =
  (typeof TuitionSessionStatus)[keyof typeof TuitionSessionStatus];

export interface TuitionBatchSessionDto {
  id: string;
  batchId: string;
  batchName: string;
  subjectId: string | null;
  subjectName: string | null;
  teacherId: string | null;
  teacherName: string | null;
  sessionDate: string;
  startTime: string;
  endTime: string;
  topic: string | null;
  notes: string | null;
  sessionStatus: TuitionSessionStatus;
  recordedCount: number;
}

export interface CreateBatchSessionRequest {
  batchId: string;
  subjectId?: string | null;
  teacherId?: string | null;
  sessionDate: string;
  startTime: string;
  endTime: string;
  topic?: string | null;
  notes?: string | null;
}

export interface TuitionAttendanceAuditDto {
  id: string;
  previousStatusName: string | null;
  newStatusName: string;
  remarks: string | null;
  changedByUserId: string;
  changedAtUtc: string;
}

export interface TuitionAttendanceRecordDto {
  attendanceId: string | null;
  enrollmentId: string;
  studentId: string;
  admissionNumber: string;
  studentName: string;
  attendanceStatusId: string | null;
  attendanceStatusName: string | null;
  countsAsPresent: boolean | null;
  remarks: string | null;
  recordedAtUtc: string | null;
  auditHistory: TuitionAttendanceAuditDto[];
}

export interface AttendanceEntryInput {
  enrollmentId: string;
  attendanceStatusId: string;
  remarks?: string | null;
}

export interface TuitionStudentAttendanceItemDto {
  attendanceId: string;
  batchSessionId: string;
  sessionDate: string;
  startTime: string;
  endTime: string;
  batchName: string;
  subjectName: string | null;
  topic: string | null;
  attendanceStatusId: string;
  attendanceStatusName: string;
  countsAsPresent: boolean;
  remarks: string | null;
  recordedAtUtc: string;
}

export interface TuitionStudentAttendanceSummaryDto {
  studentId: string;
  totalSessions: number;
  presentCount: number;
  absentCount: number;
  attendancePercentage: number;
  isLowAttendance: boolean;
  records: TuitionStudentAttendanceItemDto[];
}

export interface TuitionBatchAttendanceReportDto {
  batchId: string;
  batchName: string;
  totalMarks: number;
  presentMarks: number;
  absentMarks: number;
  attendancePercentage: number;
}

export interface TuitionLowAttendanceStudentDto {
  studentId: string;
  admissionNumber: string;
  studentName: string;
  totalSessions: number;
  presentCount: number;
  attendancePercentage: number;
}

export const TuitionBillingCycle = {
  Monthly: 1,
  Term: 2,
  OneTime: 3,
  Custom: 4,
} as const;

export type TuitionBillingCycle =
  (typeof TuitionBillingCycle)[keyof typeof TuitionBillingCycle];

export const TuitionInvoiceStatus = {
  Draft: 1,
  Issued: 2,
  PartiallyPaid: 3,
  Paid: 4,
  Cancelled: 5,
  Void: 6,
} as const;

export type TuitionInvoiceStatus =
  (typeof TuitionInvoiceStatus)[keyof typeof TuitionInvoiceStatus];

export const TuitionPaymentStatus = {
  Posted: 1,
  Reversed: 2,
  Void: 3,
} as const;

export type TuitionPaymentStatus =
  (typeof TuitionPaymentStatus)[keyof typeof TuitionPaymentStatus];

export interface TuitionFeePlanDto {
  id: string;
  planName: string;
  courseId: string | null;
  courseName: string | null;
  batchId: string | null;
  batchName: string | null;
  feeTypeId: string;
  feeTypeName: string;
  amount: number;
  billingCycle: TuitionBillingCycle;
  dueDayOfMonth: number | null;
  status: boolean;
}

export interface SaveFeePlanRequest {
  planName: string;
  courseId?: string | null;
  batchId?: string | null;
  feeTypeId: string;
  amount: number;
  billingCycle: TuitionBillingCycle;
  dueDayOfMonth?: number | null;
}

export interface TuitionInvoiceItemDto {
  id: string;
  enrollmentId: string | null;
  feePlanId: string | null;
  feeTypeId: string | null;
  description: string;
  quantity: number;
  unitAmount: number;
  discountAmount: number;
  lineTotal: number;
}

export interface TuitionInvoiceDto {
  id: string;
  invoiceNumber: string;
  studentId: string;
  admissionNumber: string;
  studentName: string;
  billingMonth: string | null;
  issueDate: string;
  dueDate: string;
  subtotal: number;
  discountAmount: number;
  taxAmount: number;
  grandTotal: number;
  paidAmount: number;
  balanceAmount: number;
  invoiceStatus: TuitionInvoiceStatus;
  notes: string | null;
  items: TuitionInvoiceItemDto[];
}

export interface GenerateConsolidatedMonthlyInvoiceRequest {
  studentId: string;
  billingMonth: string;
  issueDate?: string | null;
  dueDate?: string | null;
  discountAmount: number;
  taxAmount: number;
  notes?: string | null;
  issueImmediately: boolean;
}

export interface TuitionPaymentAllocationDto {
  id: string;
  invoiceId: string;
  invoiceNumber: string;
  allocatedAmount: number;
  allocatedAtUtc: string;
  isReversed: boolean;
}

export interface TuitionPaymentDto {
  id: string;
  paymentNumber: string;
  studentId: string;
  admissionNumber: string;
  studentName: string;
  paymentMethodId: string;
  paymentMethodName: string;
  amount: number;
  allocatedAmount: number;
  unallocatedAmount: number;
  paymentDateUtc: string;
  referenceNumber: string | null;
  notes: string | null;
  paymentStatus: TuitionPaymentStatus;
  recordedByUserId: string;
  allocations: TuitionPaymentAllocationDto[];
}

export interface RecordTuitionPaymentRequest {
  studentId: string;
  paymentMethodId: string;
  amount: number;
  referenceNumber?: string | null;
  notes?: string | null;
  allocations?: Array<{ invoiceId: string; amount: number }>;
}

export interface TuitionOutstandingInvoiceReportDto {
  invoiceId: string;
  invoiceNumber: string;
  studentId: string;
  admissionNumber: string;
  studentName: string;
  billingMonth: string | null;
  dueDate: string;
  grandTotal: number;
  paidAmount: number;
  balanceAmount: number;
  isOverdue: boolean;
}

export interface TuitionCollectionSummaryDto {
  fromDate: string;
  toDate: string;
  totalCollected: number;
  paymentCount: number;
  byPaymentMethod: Record<string, number>;
}

export interface TuitionExamDto {
  id: string;
  examName: string;
  examTypeId: string;
  examTypeName: string;
  courseId: string;
  courseName: string;
  batchId: string;
  batchName: string;
  subjectId: string | null;
  subjectName: string | null;
  examDate: string;
  maxMarks: number;
  passMarks: number;
  status: boolean;
  resultCount: number;
}

export interface CreateExamRequest {
  examName: string;
  examTypeId: string;
  courseId: string;
  batchId: string;
  subjectId?: string | null;
  examDate: string;
  maxMarks: number;
  passMarks: number;
}

export interface TuitionExamResultDto {
  id: string;
  examId: string;
  examName: string;
  examDate: string;
  subjectName: string | null;
  studentId: string;
  admissionNumber: string;
  studentName: string;
  marksObtained: number;
  maxMarks: number;
  passMarks: number;
  percentage: number;
  gradeId: string | null;
  gradeName: string | null;
  isPassed: boolean;
  rank: number;
  remarks: string | null;
}

export interface TuitionExamPerformanceReportDto {
  exam: TuitionExamDto;
  totalAppeared: number;
  passedCount: number;
  failedCount: number;
  passPercentage: number;
  averageMarks: number;
  highestMarks: number;
  rankedResults: TuitionExamResultDto[];
  topPerformers: TuitionExamResultDto[];
  needsImprovement: TuitionExamResultDto[];
}

export interface TuitionDashboardDto {
  totalStudents: number;
  activeStudents: number;
  newAdmissionsThisMonth: number;
  activeCourses: number;
  activeBatches: number;
  activeTeachers: number;
  todayAttendanceTotal: number;
  todayAttendancePresent: number;
  todayAttendancePercentage: number;
  monthlyFeeCollection: number;
  pendingFees: number;
  overdueFees: number;
  upcomingExamsCount: number;
  upcomingExams: TuitionExamDto[];
  todayAttendanceAbsent?: number;
  currentMonthPendingFees?: number;
}

export interface TuitionInstituteProfileDto {
  id: string | null;
  instituteName: string;
  logoUrl: string | null;
  address: string | null;
  phoneNumber: string | null;
  email: string | null;
  website: string | null;
  receiptHeader: string | null;
  receiptFooter: string | null;
  authorizedSignatureText: string | null;
}

export interface TuitionNoticeDto {
  id: string;
  title: string;
  message: string;
  noticeType: string;
  targetBatchId: string | null;
  targetClassId: string | null;
  startDate: string;
  expiryDate: string | null;
  createdByUserId: string | null;
  status: boolean;
  createdAtUtc: string;
}

export interface TuitionAbsentAlertDto {
  studentId: string;
  studentName: string;
  admissionNumber: string;
  batchName: string;
  sessionDate: string;
  recipientName: string;
  recipientPhone: string;
  preparedMessage: string;
}

export interface TuitionCourseRevenueRowDto {
  courseOrDescription: string;
  invoiceItemCount: number;
  totalBilled: number;
  totalCollected: number;
  outstanding: number;
}

export interface TuitionPartialPaymentInvoiceDto {
  invoiceId: string;
  invoiceNumber: string;
  studentName: string;
  admissionNumber: string;
  dueDate: string;
  grandTotal: number;
  paidAmount: number;
  balanceAmount: number;
  status: string;
}

export interface TuitionCourseEnrollmentMetric {
  courseId: string;
  courseName: string;
  batchId: string;
  batchName: string;
  activeStudentsCount: number;
  maxCapacity: number;
}
