import React, { useCallback, useEffect, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { ArrowLeft, GraduationCap, Plus, Trash2, Loader2, AlertCircle, Edit2 } from 'lucide-react';
import { Button } from '../../components/common/Button';
import { Input } from '../../components/common/Input';
import { Select } from '../../components/common/Select';
import { Card } from '../../components/common/Card';
import { Modal } from '../../components/common/Modal';
import { Badge } from '../../components/common/Badge';
import { ErrorState } from '../../components/feedback/ErrorState';
import { tuitionService } from '../../api/services/tuitionService';
import { useToast } from '../../context/ToastContext';
import {
  TuitionEnrollmentStatus,
  type TuitionBatchDto,
  type TuitionCourseDto,
  type TuitionExamResultDto,
  type TuitionInvoiceDto,
  type TuitionMasterDto,
  type TuitionPaymentDto,
  type TuitionStudentAttendanceSummaryDto,
  type TuitionStudentDetailDto,
} from '../../api/types/tuition';

const TABS = ['Overview', 'Guardians', 'Enrollments', 'Attendance', 'Fees & Payments', 'Exams & Results', 'History'] as const;
type TabName = (typeof TABS)[number];

const ENROLLMENT_STATUS_LABEL: Record<TuitionEnrollmentStatus, string> = {
  [TuitionEnrollmentStatus.Active]: 'Active',
  [TuitionEnrollmentStatus.Completed]: 'Completed',
  [TuitionEnrollmentStatus.Dropped]: 'Dropped',
  [TuitionEnrollmentStatus.Suspended]: 'Suspended',
};

export const TuitionStudentDetailPage: React.FC = () => {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { success, error: toastError } = useToast();

  const [student, setStudent] = useState<TuitionStudentDetailDto | null>(null);
  const [activeTab, setActiveTab] = useState<TabName>('Overview');
  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);

  const [relationships, setRelationships] = useState<TuitionMasterDto[]>([]);
  const [studentTypes, setStudentTypes] = useState<TuitionMasterDto[]>([]);
  const [classes, setClasses] = useState<TuitionMasterDto[]>([]);
  const [courses, setCourses] = useState<TuitionCourseDto[]>([]);
  const [batches, setBatches] = useState<TuitionBatchDto[]>([]);
  const [attendanceSummary, setAttendanceSummary] = useState<TuitionStudentAttendanceSummaryDto | null>(null);
  const [studentInvoices, setStudentInvoices] = useState<TuitionInvoiceDto[]>([]);
  const [studentPayments, setStudentPayments] = useState<TuitionPaymentDto[]>([]);
  const [studentResults, setStudentResults] = useState<TuitionExamResultDto[]>([]);

  // Edit profile modal state
  const [editOpen, setEditOpen] = useState(false);
  const [editName, setEditName] = useState('');
  const [editPhone, setEditPhone] = useState('');
  const [editEmail, setEditEmail] = useState('');
  const [editAddress, setEditAddress] = useState('');
  const [editSchool, setEditSchool] = useState('');
  const [editTypeId, setEditTypeId] = useState('');
  const [editClassId, setEditClassId] = useState('');
  const [isSavingProfile, setIsSavingProfile] = useState(false);

  // Attach guardian state
  const [gName, setGName] = useState('');
  const [gPhone, setGPhone] = useState('');
  const [gRelId, setGRelId] = useState('');

  // Quick enroll state
  const [enrollCourseId, setEnrollCourseId] = useState('');
  const [enrollBatchId, setEnrollBatchId] = useState('');

  const loadStudent = useCallback(async (signal?: AbortSignal) => {
    if (!id) return;
    setIsLoading(true);
    setLoadError(null);
    try {
      const res = await tuitionService.getStudentById(id, signal);
      if (!res.success || !res.data) throw new Error(res.message || 'Student not found.');
      setStudent(res.data);
    } catch (err: unknown) {
      if ((err as { isCanceled?: boolean })?.isCanceled) return;
      setLoadError(err instanceof Error ? err.message : 'Unable to load student.');
    } finally {
      setIsLoading(false);
    }
  }, [id]);

  useEffect(() => {
    const controller = new AbortController();
    void loadStudent(controller.signal);
    Promise.all([
      tuitionService.getMasters('guardian-relationships', { includeInactive: false }, controller.signal),
      tuitionService.getMasters('student-types', { includeInactive: false }, controller.signal),
      tuitionService.getMasters('classes', { includeInactive: false }, controller.signal),
      tuitionService.getCourses({ includeInactive: false, page: 1, pageSize: 100 }, controller.signal),
      tuitionService.getBatches({ includeInactive: false, page: 1, pageSize: 100 }, controller.signal),
      id ? tuitionService.getStudentAttendance(id, undefined, controller.signal) : Promise.resolve(null),
      id ? tuitionService.getInvoices({ studentId: id, page: 1, pageSize: 50 }, controller.signal) : Promise.resolve(null),
      id ? tuitionService.getPayments({ studentId: id, page: 1, pageSize: 50 }, controller.signal) : Promise.resolve(null),
      id ? tuitionService.getStudentResults(id, controller.signal) : Promise.resolve(null),
    ]).then(([relRes, typeRes, clsRes, courseRes, batchRes, attRes, invRes, payRes, resRes]) => {
      if (relRes.success && relRes.data) {
        setRelationships(relRes.data);
        if (relRes.data[0]) setGRelId(relRes.data[0].id);
      }
      if (typeRes.success && typeRes.data) setStudentTypes(typeRes.data);
      if (clsRes.success && clsRes.data) setClasses(clsRes.data);
      if (courseRes.success && courseRes.data) setCourses(courseRes.data.items);
      if (batchRes.success && batchRes.data) setBatches(batchRes.data.items);
      if (attRes && attRes.success && attRes.data) setAttendanceSummary(attRes.data);
      if (invRes && invRes.success && invRes.data) setStudentInvoices(invRes.data.items);
      if (payRes && payRes.success && payRes.data) setStudentPayments(payRes.data.items);
      if (resRes && resRes.success && resRes.data) setStudentResults(resRes.data);
    }).catch(() => {});
    return () => controller.abort();
  }, [loadStudent]);

  const handleAttachGuardian = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!student) return;
    setActionError(null);
    try {
      const res = await tuitionService.attachGuardian(student.id, {
        newGuardian: { fullName: gName.trim(), phoneNumber: gPhone.trim() },
        relationshipId: gRelId,
        isPrimaryContact: student.guardians.length === 0,
        isEmergencyContact: true,
      });
      if (!res.success || !res.data) throw new Error(res.message || 'Failed to add guardian.');
      setStudent(res.data);
      setGName('');
      setGPhone('');
      success('Guardian added', 'Guardian linked to student.');
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Failed to attach guardian.';
      setActionError(msg);
      toastError('Error', msg);
    }
  };

  const handleDetachGuardian = async (guardianId: string) => {
    if (!student) return;
    setActionError(null);
    try {
      const res = await tuitionService.detachGuardian(student.id, guardianId);
      if (!res.success || !res.data) throw new Error(res.message || 'Failed to remove guardian.');
      setStudent(res.data);
      success('Guardian removed', 'Guardian unlinked from student.');
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Unable to remove guardian.';
      setActionError(msg);
      toastError('Error', msg);
    }
  };

  const handleEnroll = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!student || !enrollCourseId || !enrollBatchId) return;
    setActionError(null);
    try {
      const res = await tuitionService.createEnrollment({
        studentId: student.id,
        courseId: enrollCourseId,
        batchId: enrollBatchId,
      });
      if (!res.success) throw new Error(res.message || 'Enrollment failed.');
      success('Enrolled', 'Student enrolled in course & batch.');
      await loadStudent();
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Enrollment failed.';
      setActionError(msg);
      toastError('Enrollment failed', msg);
    }
  };

  const openEditProfile = () => {
    if (!student) return;
    setEditName(student.studentName);
    setEditPhone(student.phoneNumber);
    setEditEmail(student.email ?? '');
    setEditAddress(student.address ?? '');
    setEditSchool(student.schoolOrCollegeName ?? '');
    setEditTypeId(student.studentTypeId);
    setEditClassId(student.classId ?? '');
    setEditOpen(true);
  };

  const handleSaveProfile = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!student || isSavingProfile) return;
    setActionError(null);
    if (!editName.trim() || !editPhone.trim() || !editTypeId) {
      setActionError('Student name, phone, and type are required.');
      return;
    }
    setIsSavingProfile(true);
    try {
      const res = await tuitionService.updateStudent(student.id, {
        studentName: editName.trim(),
        dateOfBirth: student.dateOfBirth,
        gender: student.gender,
        phoneNumber: editPhone.trim(),
        email: editEmail.trim() || null,
        address: editAddress.trim() || null,
        studentTypeId: editTypeId,
        schoolOrCollegeName: editSchool.trim() || null,
        classId: editClassId || null,
        admissionDate: student.admissionDate,
      });
      if (!res.success || !res.data) throw new Error(res.message || 'Update failed.');
      setStudent(res.data);
      setEditOpen(false);
      success('Profile updated', `${res.data.studentName} saved.`);
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Unable to update student.';
      setActionError(msg);
      toastError('Update failed', msg);
    } finally {
      setIsSavingProfile(false);
    }
  };

  if (isLoading) {
    return <div role="status" className="py-12 flex justify-center gap-2 text-slate-500"><Loader2 className="w-5 h-5 animate-spin text-blue-600" /><span>Loading student...</span></div>;
  }

  if (loadError || !student) {
    return <ErrorState title="Unable to load student" message={loadError ?? 'Student not found.'} onRetry={() => void loadStudent()} />;
  }

  const courseBatches = batches.filter((b) => b.courseId === enrollCourseId);

  return (
    <div className="space-y-6">
      <div>
        <Button size="sm" variant="ghost" leftIcon={<ArrowLeft className="w-4 h-4" />} onClick={() => navigate('/tuition/students')}>
          Back to Students
        </Button>
        <div className="flex flex-wrap items-center justify-between gap-2.5 mt-2">
          <div className="flex flex-wrap items-center gap-2.5">
            <GraduationCap className="w-6 h-6 text-blue-600" />
            <h1 className="text-2xl font-bold text-slate-900 dark:text-slate-100">{student.studentName}</h1>
            <Badge variant="brand">{student.admissionNumber}</Badge>
            <Badge variant={student.status ? 'success' : 'danger'}>{student.status ? 'Active' : 'Inactive'}</Badge>
          </div>
          <Button size="sm" variant="outline" leftIcon={<Edit2 className="w-3.5 h-3.5" />} onClick={openEditProfile}>
            Edit Profile
          </Button>
        </div>
      </div>

      {actionError && (
        <div role="alert" className="p-3 rounded-xl bg-rose-50 border border-rose-200 flex gap-2 text-xs text-rose-700">
          <AlertCircle className="w-4 h-4 shrink-0" /><span>{actionError}</span>
        </div>
      )}

      <div className="flex flex-wrap gap-1.5 border-b border-slate-200 dark:border-slate-800 pb-2" role="tablist">
        {TABS.map((tab) => (
          <button
            key={tab}
            type="button"
            role="tab"
            aria-selected={activeTab === tab}
            onClick={() => setActiveTab(tab)}
            className={`px-3 py-1.5 rounded-lg text-xs font-semibold cursor-pointer transition-colors ${
              activeTab === tab ? 'bg-blue-600 text-white' : 'text-slate-600 dark:text-slate-300 hover:bg-slate-100 dark:hover:bg-slate-800'
            }`}
          >
            {tab}
          </button>
        ))}
      </div>

      {activeTab === 'Overview' && (
        <Card title="Student Overview">
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-4 text-xs">
            <div><p className="text-slate-400 uppercase">Type</p><p className="font-semibold mt-0.5">{student.studentTypeName}</p></div>
            <div><p className="text-slate-400 uppercase">Class / Grade</p><p className="font-semibold mt-0.5">{student.className || 'N/A'}</p></div>
            <div><p className="text-slate-400 uppercase">Phone</p><p className="font-semibold mt-0.5">{student.phoneNumber}</p></div>
            <div><p className="text-slate-400 uppercase">Email</p><p className="font-semibold mt-0.5">{student.email || '—'}</p></div>
            <div><p className="text-slate-400 uppercase">School / College</p><p className="font-semibold mt-0.5">{student.schoolOrCollegeName || '—'}</p></div>
            <div><p className="text-slate-400 uppercase">Admission Date</p><p className="font-semibold mt-0.5">{student.admissionDate}</p></div>
          </div>
        </Card>
      )}

      {activeTab === 'Guardians' && (
        <div className="space-y-4">
          <Card title="Linked Guardians">
            {student.guardians.length === 0 ? (
              <p className="text-xs text-slate-500">No guardians linked.</p>
            ) : (
              <div className="space-y-2">
                {student.guardians.map((g) => (
                  <div key={g.linkId} className="p-3 rounded-lg border border-slate-200 dark:border-slate-800 flex items-center justify-between text-xs">
                    <div>
                      <p className="font-semibold">{g.guardianName} <Badge variant="neutral" size="sm">{g.relationshipName}</Badge></p>
                      <p className="text-slate-500">{g.phoneNumber}</p>
                    </div>
                    <Button size="sm" variant="ghost" leftIcon={<Trash2 className="w-3.5 h-3.5 text-rose-500" />} onClick={() => void handleDetachGuardian(g.guardianId)}>
                      Remove
                    </Button>
                  </div>
                ))}
              </div>
            )}
          </Card>

          <Card title="Add Guardian">
            <form onSubmit={handleAttachGuardian} className="grid grid-cols-1 sm:grid-cols-4 gap-3 items-end">
              <Input label="Guardian Name" value={gName} onChange={(e) => setGName(e.target.value)} required />
              <Input label="Phone" value={gPhone} onChange={(e) => setGPhone(e.target.value)} required />
              <Select label="Relationship" value={gRelId} onChange={(e) => setGRelId(e.target.value)} options={relationships.map((r) => ({ value: r.id, label: r.name }))} />
              <Button type="submit" variant="primary" leftIcon={<Plus className="w-4 h-4" />}>Link Guardian</Button>
            </form>
          </Card>
        </div>
      )}

      {activeTab === 'Enrollments' && (
        <div className="space-y-4">
          <Card title="Course & Batch Enrollments">
            {student.enrollments.length === 0 ? (
              <p className="text-xs text-slate-500">No enrollments yet.</p>
            ) : (
              <div className="space-y-2">
                {student.enrollments.map((en) => (
                  <div key={en.id} className="p-3 rounded-lg border border-slate-200 dark:border-slate-800 flex items-center justify-between text-xs">
                    <div>
                      <p className="font-semibold">{en.courseName} — {en.batchName}</p>
                      <p className="text-slate-500">Start: {en.startDate}</p>
                    </div>
                    <Badge variant={en.enrollmentStatus === TuitionEnrollmentStatus.Active ? 'success' : 'neutral'}>
                      {ENROLLMENT_STATUS_LABEL[en.enrollmentStatus]}
                    </Badge>
                  </div>
                ))}
              </div>
            )}
          </Card>

          <Card title="Enroll in Course & Batch">
            <form onSubmit={handleEnroll} className="grid grid-cols-1 sm:grid-cols-3 gap-3 items-end">
              <Select
                label="Course"
                value={enrollCourseId}
                onChange={(e) => { setEnrollCourseId(e.target.value); setEnrollBatchId(''); }}
                options={[{ value: '', label: 'Select course...' }, ...courses.map((c) => ({ value: c.id, label: c.courseName }))]}
              />
              <Select
                label="Batch"
                value={enrollBatchId}
                onChange={(e) => setEnrollBatchId(e.target.value)}
                options={[{ value: '', label: 'Select batch...' }, ...courseBatches.map((b) => ({ value: b.id, label: `${b.batchName} (${b.activeEnrollmentCount}/${b.maxCapacity})` }))]}
              />
              <Button type="submit" variant="primary" leftIcon={<Plus className="w-4 h-4" />}>Enroll Student</Button>
            </form>
          </Card>
        </div>
      )}

      {activeTab === 'Attendance' && (
        <Card
          title="Attendance History"
          description={
            attendanceSummary
              ? `Present: ${attendanceSummary.presentCount}/${attendanceSummary.totalSessions} (${attendanceSummary.attendancePercentage}%)`
              : undefined
          }
        >
          {!attendanceSummary || attendanceSummary.records.length === 0 ? (
            <p className="text-xs text-slate-500">No attendance records recorded for {student.studentName} yet.</p>
          ) : (
            <div className="space-y-2 text-xs">
              {attendanceSummary.isLowAttendance && (
                <div className="p-2.5 rounded-lg bg-amber-50 border border-amber-200 text-amber-800">
                  Low attendance alert: below 75% ({attendanceSummary.attendancePercentage}%).
                </div>
              )}
              {attendanceSummary.records.map((r) => (
                <div key={r.attendanceId} className="p-2.5 rounded-lg border border-slate-200 dark:border-slate-800 flex justify-between items-center">
                  <div>
                    <p className="font-semibold">{r.sessionDate} • {r.batchName}</p>
                    <p className="text-slate-500">{r.subjectName ? `${r.subjectName} • ` : ''}{r.topic || 'Session'}{r.remarks ? ` (${r.remarks})` : ''}</p>
                  </div>
                  <Badge variant={r.countsAsPresent ? 'success' : 'danger'} size="sm">{r.attendanceStatusName}</Badge>
                </div>
              ))}
            </div>
          )}
        </Card>
      )}

      {activeTab === 'Fees & Payments' && (
        <div className="space-y-4">
          <Card title={`Invoices (${studentInvoices.length})`}>
            {studentInvoices.length === 0 ? (
              <p className="text-xs text-slate-500">No invoices generated for {student.studentName} yet.</p>
            ) : (
              <div className="space-y-2 text-xs">
                {studentInvoices.map((inv) => (
                  <div key={inv.id} className="p-2.5 rounded-lg border border-slate-200 dark:border-slate-800 flex justify-between">
                    <span><strong>{inv.invoiceNumber}</strong> {inv.billingMonth ? `(${inv.billingMonth})` : ''} • Due {inv.dueDate}</span>
                    <span>Total: {inv.grandTotal.toFixed(2)} • Balance: <strong>{inv.balanceAmount.toFixed(2)}</strong></span>
                  </div>
                ))}
              </div>
            )}
          </Card>
          <Card title={`Payments (${studentPayments.length})`}>
            {studentPayments.length === 0 ? (
              <p className="text-xs text-slate-500">No payments recorded for {student.studentName} yet.</p>
            ) : (
              <div className="space-y-2 text-xs">
                {studentPayments.map((p) => (
                  <div key={p.id} className="p-2.5 rounded-lg border border-slate-200 dark:border-slate-800 flex justify-between">
                    <span><strong>{p.paymentNumber}</strong> ({p.paymentMethodName})</span>
                    <span>Amount: <strong>{p.amount.toFixed(2)}</strong></span>
                  </div>
                ))}
              </div>
            )}
          </Card>
        </div>
      )}

      {activeTab === 'Exams & Results' && (
        <Card title={`Exam Results (${studentResults.length})`}>
          {studentResults.length === 0 ? (
            <p className="text-xs text-slate-500">No exam results recorded for {student.studentName} yet.</p>
          ) : (
            <div className="space-y-2 text-xs">
              {studentResults.map((r) => (
                <div key={r.id} className="p-2.5 rounded-lg border border-slate-200 dark:border-slate-800 flex justify-between items-center">
                  <div>
                    <p className="font-semibold">{r.examName} ({r.examDate})</p>
                    {r.subjectName && <p className="text-slate-500">{r.subjectName}</p>}
                  </div>
                  <div className="flex items-center gap-2">
                    <span>{r.marksObtained}/{r.maxMarks} ({r.percentage}%)</span>
                    {r.gradeName && <Badge variant="brand" size="sm">{r.gradeName}</Badge>}
                    <Badge variant={r.isPassed ? 'success' : 'danger'} size="sm">{r.isPassed ? 'Pass' : 'Fail'}</Badge>
                  </div>
                </div>
              ))}
            </div>
          )}
        </Card>
      )}

      {activeTab === 'History' && (
        <Card title="Audit & Enrollment History">
          <p className="text-xs text-slate-500">Created UTC: {student.createdAtUtc} • Total Enrollments: {student.enrollments.length}</p>
        </Card>
      )}

      <Modal isOpen={editOpen} onClose={() => !isSavingProfile && setEditOpen(false)} title="Edit Student Profile" size="lg">
        <form onSubmit={handleSaveProfile} className="space-y-4" noValidate>
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <Input label="Student Name" value={editName} onChange={(e) => setEditName(e.target.value)} required />
            <Input label="Phone Number" value={editPhone} onChange={(e) => setEditPhone(e.target.value)} required />
          </div>
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <Input label="Email" type="email" value={editEmail} onChange={(e) => setEditEmail(e.target.value)} />
            <Input label="School / College" value={editSchool} onChange={(e) => setEditSchool(e.target.value)} />
          </div>
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <Select label="Student Type" value={editTypeId} onChange={(e) => setEditTypeId(e.target.value)} options={studentTypes.map((t) => ({ value: t.id, label: t.name }))} required />
            <Select label="Class / Grade" value={editClassId} onChange={(e) => setEditClassId(e.target.value)} options={[{ value: '', label: 'Optional / N/A' }, ...classes.map((c) => ({ value: c.id, label: c.name }))]} />
          </div>
          <Input label="Address" value={editAddress} onChange={(e) => setEditAddress(e.target.value)} />
          <div className="pt-2 flex justify-end gap-2">
            <Button type="button" variant="outline" onClick={() => setEditOpen(false)}>Cancel</Button>
            <Button type="submit" variant="primary" isLoading={isSavingProfile}>Save Changes</Button>
          </div>
        </form>
      </Modal>
    </div>
  );
};

export default TuitionStudentDetailPage;
