import React, { useCallback, useEffect, useState } from 'react';
import { ClipboardList, Plus, Loader2, AlertCircle } from 'lucide-react';
import { Button } from '../../components/common/Button';
import { Select } from '../../components/common/Select';
import { Card } from '../../components/common/Card';
import { Modal } from '../../components/common/Modal';
import { Badge } from '../../components/common/Badge';
import { Pagination } from '../../components/common/Pagination';
import { EmptyState } from '../../components/feedback/EmptyState';
import { ErrorState } from '../../components/feedback/ErrorState';
import { tuitionService } from '../../api/services/tuitionService';
import { useToast } from '../../context/ToastContext';
import {
  TuitionEnrollmentStatus,
  type TuitionBatchDto,
  type TuitionCourseDto,
  type TuitionEnrollmentDto,
  type TuitionStudentSummaryDto,
} from '../../api/types/tuition';

const STATUS_META: Record<TuitionEnrollmentStatus, { label: string; variant: 'success' | 'brand' | 'danger' | 'warning' }> = {
  [TuitionEnrollmentStatus.Active]: { label: 'Active', variant: 'success' },
  [TuitionEnrollmentStatus.Completed]: { label: 'Completed', variant: 'brand' },
  [TuitionEnrollmentStatus.Dropped]: { label: 'Dropped', variant: 'danger' },
  [TuitionEnrollmentStatus.Suspended]: { label: 'Suspended', variant: 'warning' },
};

export const TuitionEnrollmentsPage: React.FC = () => {
  const { success, error: toastError } = useToast();
  const [enrollments, setEnrollments] = useState<TuitionEnrollmentDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const pageSize = 10;
  const [statusFilter, setStatusFilter] = useState<'' | TuitionEnrollmentStatus>('');

  const [students, setStudents] = useState<TuitionStudentSummaryDto[]>([]);
  const [courses, setCourses] = useState<TuitionCourseDto[]>([]);
  const [batches, setBatches] = useState<TuitionBatchDto[]>([]);

  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  const [modalOpen, setModalOpen] = useState(false);
  const [studentId, setStudentId] = useState('');
  const [courseId, setCourseId] = useState('');
  const [batchId, setBatchId] = useState('');
  const [formError, setFormError] = useState<string | null>(null);
  const [isSaving, setIsSaving] = useState(false);

  useEffect(() => {
    const controller = new AbortController();
    Promise.all([
      tuitionService.getStudents({ includeInactive: false, page: 1, pageSize: 100 }, controller.signal),
      tuitionService.getCourses({ includeInactive: false, page: 1, pageSize: 100 }, controller.signal),
      tuitionService.getBatches({ includeInactive: false, page: 1, pageSize: 100 }, controller.signal),
    ]).then(([s, c, b]) => {
      if (s.success && s.data) setStudents(s.data.items);
      if (c.success && c.data) setCourses(c.data.items);
      if (b.success && b.data) setBatches(b.data.items);
    }).catch(() => {});
    return () => controller.abort();
  }, []);

  const loadEnrollments = useCallback(async (signal?: AbortSignal) => {
    setIsLoading(true);
    setLoadError(null);
    try {
      const res = await tuitionService.getEnrollments({ enrollmentStatus: statusFilter, page, pageSize }, signal);
      if (!res.success || !res.data) throw new Error(res.message || 'Failed to load enrollments.');
      setEnrollments(res.data.items);
      setTotalCount(res.data.totalCount);
    } catch (err: unknown) {
      if ((err as { isCanceled?: boolean })?.isCanceled) return;
      setLoadError(err instanceof Error ? err.message : 'Unable to load enrollments.');
    } finally {
      setIsLoading(false);
    }
  }, [statusFilter, page]);

  useEffect(() => {
    const controller = new AbortController();
    void loadEnrollments(controller.signal);
    return () => controller.abort();
  }, [loadEnrollments]);

  const handleEnroll = async (e: React.FormEvent) => {
    e.preventDefault();
    if (isSaving) return;
    setFormError(null);
    if (!studentId || !courseId || !batchId) {
      setFormError('Student, course, and batch are required.');
      return;
    }
    setIsSaving(true);
    try {
      const res = await tuitionService.createEnrollment({ studentId, courseId, batchId });
      if (!res.success) throw new Error(res.message || 'Enrollment failed.');
      success('Enrolled', 'Student enrolled in selected course and batch.');
      setModalOpen(false);
      await loadEnrollments();
    } catch (err: unknown) {
      setFormError(err instanceof Error ? err.message : 'Enrollment failed.');
    } finally {
      setIsSaving(false);
    }
  };

  const handleStatusChange = async (id: string, status: TuitionEnrollmentStatus) => {
    try {
      const res = await tuitionService.changeEnrollmentStatus(id, { status });
      if (!res.success) throw new Error(res.message || 'Status change failed.');
      success('Updated', `Enrollment marked ${STATUS_META[status].label}.`);
      await loadEnrollments();
    } catch (err: unknown) {
      toastError('Update failed', err instanceof Error ? err.message : 'Unable to update status.');
    }
  };

  const courseBatches = batches.filter((b) => b.courseId === courseId);

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-900 dark:text-slate-100 flex items-center gap-2.5"><ClipboardList className="w-6 h-6 text-blue-600" />Enrollments</h1>
          <p className="text-sm text-slate-500 mt-1">Enroll students in multiple courses and batches simultaneously.</p>
        </div>
        <Button variant="primary" leftIcon={<Plus className="w-4 h-4" />} onClick={() => { setStudentId(students[0]?.id ?? ''); setCourseId(courses[0]?.id ?? ''); setBatchId(''); setFormError(null); setModalOpen(true); }}>
          New Enrollment
        </Button>
      </div>

      <div className="max-w-xs">
        <Select
          label="Status Filter"
          value={String(statusFilter)}
          onChange={(e) => { setStatusFilter(e.target.value ? Number(e.target.value) as TuitionEnrollmentStatus : ''); setPage(1); }}
          options={[
            { value: '', label: 'All Statuses' },
            { value: String(TuitionEnrollmentStatus.Active), label: 'Active' },
            { value: String(TuitionEnrollmentStatus.Completed), label: 'Completed' },
            { value: String(TuitionEnrollmentStatus.Dropped), label: 'Dropped' },
            { value: String(TuitionEnrollmentStatus.Suspended), label: 'Suspended' },
          ]}
        />
      </div>

      {loadError ? <ErrorState title="Unable to load enrollments" message={loadError} onRetry={() => void loadEnrollments()} /> : isLoading ? (
        <Card><div role="status" className="py-10 flex justify-center gap-2 text-slate-500"><Loader2 className="w-5 h-5 animate-spin text-blue-600" /><span>Loading...</span></div></Card>
      ) : enrollments.length === 0 ? (
        <EmptyState title="No enrollments found" description="Enroll a student into a course and batch to start tracking attendance and fees." actionLabel="New Enrollment" onAction={() => setModalOpen(true)} />
      ) : (
        <div className="space-y-3">
          {enrollments.map((en) => {
            const meta = STATUS_META[en.enrollmentStatus];
            return (
              <Card key={en.id}>
                <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
                  <div>
                    <div className="flex items-center gap-2 flex-wrap">
                      <span className="font-mono text-xs font-bold text-blue-600">{en.admissionNumber}</span>
                      <h2 className="text-sm font-semibold">{en.studentName}</h2>
                      <Badge variant={meta.variant} size="sm">{meta.label}</Badge>
                    </div>
                    <p className="text-xs text-slate-500 mt-1">{en.courseName} • {en.batchName} • Start: {en.startDate}</p>
                  </div>
                  <div className="flex gap-1.5">
                    {en.enrollmentStatus === TuitionEnrollmentStatus.Active && (
                      <>
                        <Button size="sm" variant="outline" onClick={() => void handleStatusChange(en.id, TuitionEnrollmentStatus.Completed)}>Complete</Button>
                        <Button size="sm" variant="ghost" onClick={() => void handleStatusChange(en.id, TuitionEnrollmentStatus.Dropped)}>Drop</Button>
                      </>
                    )}
                  </div>
                </div>
              </Card>
            );
          })}
          <Pagination currentPage={page} totalPages={Math.max(1, Math.ceil(totalCount / pageSize))} totalItems={totalCount} pageSize={pageSize} onPageChange={setPage} />
        </div>
      )}

      <Modal isOpen={modalOpen} onClose={() => !isSaving && setModalOpen(false)} title="New Enrollment">
        <form onSubmit={handleEnroll} className="space-y-4" noValidate>
          {formError && <div role="alert" className="p-3 rounded-xl bg-rose-50 border border-rose-200 flex gap-2 text-xs text-rose-700"><AlertCircle className="w-4 h-4 shrink-0" /><span>{formError}</span></div>}
          <Select label="Student" value={studentId} onChange={(e) => setStudentId(e.target.value)} options={[{ value: '', label: 'Select student...' }, ...students.map((s) => ({ value: s.id, label: `${s.studentName} (${s.admissionNumber})` }))]} required />
          <Select label="Course" value={courseId} onChange={(e) => { setCourseId(e.target.value); setBatchId(''); }} options={[{ value: '', label: 'Select course...' }, ...courses.map((c) => ({ value: c.id, label: c.courseName }))]} required />
          <Select label="Batch" value={batchId} onChange={(e) => setBatchId(e.target.value)} options={[{ value: '', label: 'Select batch...' }, ...courseBatches.map((b) => ({ value: b.id, label: `${b.batchName} (${b.activeEnrollmentCount}/${b.maxCapacity})` }))]} required />
          <div className="pt-2 flex justify-end gap-2">
            <Button type="button" variant="outline" onClick={() => setModalOpen(false)}>Cancel</Button>
            <Button type="submit" variant="primary" isLoading={isSaving}>Enroll</Button>
          </div>
        </form>
      </Modal>
    </div>
  );
};

export default TuitionEnrollmentsPage;
