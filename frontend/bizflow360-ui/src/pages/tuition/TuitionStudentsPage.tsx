import React, { useCallback, useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { GraduationCap, Plus, Search, Eye, Trash2, RotateCcw, Loader2, AlertCircle } from 'lucide-react';
import { Button } from '../../components/common/Button';
import { Input } from '../../components/common/Input';
import { Select } from '../../components/common/Select';
import { Card } from '../../components/common/Card';
import { Modal } from '../../components/common/Modal';
import { Badge } from '../../components/common/Badge';
import { Pagination } from '../../components/common/Pagination';
import { EmptyState } from '../../components/feedback/EmptyState';
import { ErrorState } from '../../components/feedback/ErrorState';
import { tuitionService } from '../../api/services/tuitionService';
import { useToast } from '../../context/ToastContext';
import type { TuitionMasterDto, TuitionStudentSummaryDto } from '../../api/types/tuition';

export const TuitionStudentsPage: React.FC = () => {
  const navigate = useNavigate();
  const { success, error: toastError } = useToast();

  const [students, setStudents] = useState<TuitionStudentSummaryDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const pageSize = 10;
  const [includeInactive, setIncludeInactive] = useState(false);
  const [searchInput, setSearchInput] = useState('');
  const [searchQuery, setSearchQuery] = useState('');
  const [filterTypeId, setFilterTypeId] = useState('');
  const [filterClassId, setFilterClassId] = useState('');
  const [filterCourseId, setFilterCourseId] = useState('');
  const [filterBatchId, setFilterBatchId] = useState('');
  const [sortBy, setSortBy] = useState('');

  const [studentTypes, setStudentTypes] = useState<TuitionMasterDto[]>([]);
  const [classes, setClasses] = useState<TuitionMasterDto[]>([]);
  const [courses, setCourses] = useState<{ id: string; courseName: string }[]>([]);
  const [batches, setBatches] = useState<{ id: string; batchName: string }[]>([]);
  const [relationships, setRelationships] = useState<TuitionMasterDto[]>([]);

  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  // Create Student Modal
  const [modalOpen, setModalOpen] = useState(false);
  const [studentName, setStudentName] = useState('');
  const [admissionNumber, setAdmissionNumber] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [alternatePhone, setAlternatePhone] = useState('');
  const [emergencyContact, setEmergencyContact] = useState('');
  const [notes, setNotes] = useState('');
  const [email, setEmail] = useState('');
  const [studentTypeId, setStudentTypeId] = useState('');
  const [classId, setClassId] = useState('');
  const [schoolOrCollege, setSchoolOrCollege] = useState('');
  const [guardianName, setGuardianName] = useState('');
  const [guardianPhone, setGuardianPhone] = useState('');
  const [relationshipId, setRelationshipId] = useState('');
  const [formError, setFormError] = useState<string | null>(null);
  const [isSaving, setIsSaving] = useState(false);

  useEffect(() => {
    const controller = new AbortController();
    Promise.all([
      tuitionService.getMasters('student-types', { includeInactive: false }, controller.signal),
      tuitionService.getMasters('classes', { includeInactive: false }, controller.signal),
      tuitionService.getMasters('guardian-relationships', { includeInactive: false }, controller.signal),
    ]).then(([typesRes, clsRes, relRes]) => {
      if (typesRes.success && typesRes.data) setStudentTypes(typesRes.data);
      if (clsRes.success && clsRes.data) setClasses(clsRes.data);
      if (relRes.success && relRes.data) setRelationships(relRes.data);
    }).catch(() => {});

    tuitionService.getCourses({ includeInactive: false, page: 1, pageSize: 100 }, controller.signal)
      .then((r) => { if (r.success && r.data) setCourses(r.data.items); })
      .catch(() => {});
    tuitionService.getBatches({ includeInactive: false, page: 1, pageSize: 100 }, controller.signal)
      .then((r) => { if (r.success && r.data) setBatches(r.data.items); })
      .catch(() => {});

    return () => controller.abort();
  }, []);

  const loadStudents = useCallback(async (signal?: AbortSignal) => {
    setIsLoading(true);
    setLoadError(null);
    try {
      const res = await tuitionService.getStudents(
        {
          includeInactive,
          search: searchQuery,
          studentTypeId: filterTypeId || undefined,
          classId: filterClassId || undefined,
          courseId: filterCourseId || undefined,
          batchId: filterBatchId || undefined,
          sortBy: sortBy || undefined,
          page,
          pageSize,
        },
        signal
      );
      if (!res.success || !res.data) throw new Error(res.message || 'Failed to load students.');
      setStudents(res.data.items);
      setTotalCount(res.data.totalCount);
    } catch (err: unknown) {
      if ((err as { isCanceled?: boolean })?.isCanceled) return;
      setLoadError(err instanceof Error ? err.message : 'Unable to load students.');
    } finally {
      setIsLoading(false);
    }
  }, [includeInactive, searchQuery, filterTypeId, filterClassId, filterCourseId, filterBatchId, sortBy, page]);

  useEffect(() => {
    const controller = new AbortController();
    void loadStudents(controller.signal);
    return () => controller.abort();
  }, [loadStudents]);

  const selectedStudentType = studentTypes.find((t) => t.id === studentTypeId);
  const requiresGuardian = Boolean(selectedStudentType?.requiresGuardian);

  const openCreateModal = () => {
    setStudentName('');
    setAdmissionNumber('');
    setPhoneNumber('');
    setEmail('');
    setStudentTypeId(studentTypes[0]?.id ?? '');
    setClassId('');
    setSchoolOrCollege('');
    setGuardianName('');
    setGuardianPhone('');
    setRelationshipId(relationships[0]?.id ?? '');
    setFormError(null);
    setModalOpen(true);
  };

  const handleCreateStudent = async (e: React.FormEvent) => {
    e.preventDefault();
    if (isSaving) return;
    setFormError(null);

    if (!studentName.trim() || !phoneNumber.trim() || !studentTypeId) {
      setFormError('Student name, phone number, and student type are required.');
      return;
    }

    if (requiresGuardian && (!guardianName.trim() || !guardianPhone.trim() || !relationshipId)) {
      setFormError('School students require a primary guardian (name, phone, and relationship).');
      return;
    }

    setIsSaving(true);
    try {
      const res = await tuitionService.createStudent({
        admissionNumber: admissionNumber.trim() || null,
        studentName: studentName.trim(),
        phoneNumber: phoneNumber.trim(),
        email: email.trim() || null,
        studentTypeId,
        classId: classId || null,
        schoolOrCollegeName: schoolOrCollege.trim() || null,
        alternatePhone: alternatePhone.trim() || null,
        emergencyContact: emergencyContact.trim() || null,
        notes: notes.trim() || null,
        primaryGuardian: guardianName.trim()
          ? {
              newGuardian: { fullName: guardianName.trim(), phoneNumber: guardianPhone.trim() },
              relationshipId: relationshipId || relationships[0]?.id || '',
              isPrimaryContact: true,
              isEmergencyContact: true,
            }
          : null,
      });
      if (!res.success || !res.data) throw new Error(res.message || 'Failed to create student.');
      success('Student created', `${res.data.studentName} (${res.data.admissionNumber}) added.`);
      setModalOpen(false);
      await loadStudents();
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Unable to create student.';
      setFormError(msg);
      toastError('Create failed', msg);
    } finally {
      setIsSaving(false);
    }
  };

  const handleDeactivate = async (s: TuitionStudentSummaryDto) => {
    if (!window.confirm(`Deactivate student "${s.studentName}"?`)) return;
    try {
      const res = await tuitionService.softDeleteStudent(s.id);
      if (!res.success) throw new Error(res.message || 'Deactivate failed.');
      success('Student deactivated', `${s.studentName} marked inactive.`);
      await loadStudents();
    } catch (err: unknown) {
      toastError('Action failed', err instanceof Error ? err.message : 'Unable to deactivate student.');
    }
  };

  const handleRestore = async (s: TuitionStudentSummaryDto) => {
    try {
      const res = await tuitionService.restoreStudent(s.id);
      if (!res.success) throw new Error(res.message || 'Restore failed.');
      success('Student restored', `${s.studentName} is now active.`);
      await loadStudents();
    } catch (err: unknown) {
      toastError('Restore failed', err instanceof Error ? err.message : 'Unable to restore student.');
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold tracking-tight text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
            <GraduationCap className="w-6 h-6 text-blue-600" />
            Students
          </h1>
          <p className="text-sm text-slate-500 dark:text-slate-400 mt-1">
            Manage School Tuition and Competitive Exam Coaching students.
          </p>
        </div>
        <Button variant="primary" leftIcon={<Plus className="w-4 h-4" />} onClick={openCreateModal}>
          Add Student
        </Button>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-4 gap-3 items-end">
        <Select
          label="Student Type"
          value={filterTypeId}
          onChange={(e) => { setFilterTypeId(e.target.value); setPage(1); }}
          options={[{ value: '', label: 'All Types' }, ...studentTypes.map((t) => ({ value: t.id, label: t.name }))]}
        />
        <Select
          label="Class / Grade"
          value={filterClassId}
          onChange={(e) => { setFilterClassId(e.target.value); setPage(1); }}
          options={[{ value: '', label: 'All Classes' }, ...classes.map((c) => ({ value: c.id, label: c.name }))]}
        />
        <Select
          label="Course"
          value={filterCourseId}
          onChange={(e) => { setFilterCourseId(e.target.value); setPage(1); }}
          options={[{ value: '', label: 'All Courses' }, ...courses.map((c) => ({ value: c.id, label: c.courseName }))]}
        />
        <Select
          label="Batch"
          value={filterBatchId}
          onChange={(e) => { setFilterBatchId(e.target.value); setPage(1); }}
          options={[{ value: '', label: 'All Batches' }, ...batches.map((b) => ({ value: b.id, label: b.batchName }))]}
        />
        <Select
          label="Sort"
          value={sortBy}
          onChange={(e) => { setSortBy(e.target.value); setPage(1); }}
          options={[
            { value: '', label: 'Newest First' },
            { value: 'name_asc', label: 'Name (A-Z)' },
            { value: 'name_desc', label: 'Name (Z-A)' },
            { value: 'admission_asc', label: 'Admission No' },
          ]}
        />
        <form
          onSubmit={(e) => { e.preventDefault(); setPage(1); setSearchQuery(searchInput.trim()); }}
          className="flex gap-2"
        >
          <Input label="Search" placeholder="Name, adm #, phone..." value={searchInput} onChange={(e) => setSearchInput(e.target.value)} leftIcon={<Search className="w-4 h-4" />} />
          <Button type="submit" variant="outline" className="mt-6">Go</Button>
        </form>
        <label className="flex items-center gap-2 text-xs font-medium text-slate-600 dark:text-slate-300 pb-2 cursor-pointer">
          <input type="checkbox" checked={includeInactive} onChange={(e) => { setIncludeInactive(e.target.checked); setPage(1); }} />
          Show Inactive
        </label>
      </div>

      {loadError ? (
        <ErrorState title="Unable to load students" message={loadError} onRetry={() => void loadStudents()} />
      ) : isLoading ? (
        <Card><div role="status" className="py-10 flex justify-center gap-2 text-slate-500"><Loader2 className="w-5 h-5 animate-spin text-blue-600" /><span className="text-sm">Loading students...</span></div></Card>
      ) : students.length === 0 ? (
        <EmptyState title="No students found" description="Register a school or competitive exam student to begin enrolling in courses and batches." actionLabel="Add Student" onAction={openCreateModal} />
      ) : (
        <div className="space-y-3">
          {students.map((s) => (
            <Card key={s.id} className="bg-white dark:bg-slate-900 border-slate-200/90 dark:border-slate-800">
              <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
                <div>
                  <div className="flex items-center gap-2 flex-wrap">
                    <span className="font-mono text-xs font-bold text-blue-600">{s.admissionNumber}</span>
                    <h2 className="text-sm font-semibold text-slate-900 dark:text-slate-100">{s.studentName}</h2>
                    <Badge variant="brand" size="sm">{s.studentTypeName}</Badge>
                    {s.className && <Badge variant="neutral" size="sm">{s.className}</Badge>}
                    <Badge variant={s.status ? 'success' : 'danger'} size="sm">{s.status ? 'Active' : 'Inactive'}</Badge>
                  </div>
                  <p className="text-xs text-slate-500 mt-1">
                    Phone: {s.phoneNumber}{s.schoolOrCollegeName ? ` • ${s.schoolOrCollegeName}` : ''}
                  </p>
                </div>
                <div className="flex items-center gap-2">
                  <Button size="sm" variant="outline" leftIcon={<Eye className="w-3.5 h-3.5" />} onClick={() => navigate(`/tuition/students/${s.id}`)}>
                    Details
                  </Button>
                  {s.status ? (
                    <Button size="sm" variant="ghost" leftIcon={<Trash2 className="w-3.5 h-3.5 text-rose-500" />} onClick={() => void handleDeactivate(s)}>
                      Deactivate
                    </Button>
                  ) : (
                    <Button size="sm" variant="outline" leftIcon={<RotateCcw className="w-3.5 h-3.5 text-emerald-600" />} onClick={() => void handleRestore(s)}>
                      Restore
                    </Button>
                  )}
                </div>
              </div>
            </Card>
          ))}
          <Pagination currentPage={page} totalPages={Math.max(1, Math.ceil(totalCount / pageSize))} totalItems={totalCount} pageSize={pageSize} onPageChange={setPage} />
        </div>
      )}

      <Modal isOpen={modalOpen} onClose={() => !isSaving && setModalOpen(false)} title="Add Student" size="lg">
        <form onSubmit={handleCreateStudent} className="space-y-4" noValidate>
          {formError && (
            <div role="alert" className="p-3 rounded-xl bg-rose-50 border border-rose-200 flex gap-2 text-xs text-rose-700">
              <AlertCircle className="w-4 h-4 shrink-0" /><span>{formError}</span>
            </div>
          )}
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <Input label="Student Name" value={studentName} onChange={(e) => setStudentName(e.target.value)} required />
            <Input label="Admission Number" value={admissionNumber} onChange={(e) => setAdmissionNumber(e.target.value)} placeholder="Auto-generated if blank" />
          </div>
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <Input label="Phone Number" value={phoneNumber} onChange={(e) => setPhoneNumber(e.target.value)} required />
            <Input label="Email" type="email" value={email} onChange={(e) => setEmail(e.target.value)} />
          </div>
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <Input label="Alternate Phone" value={alternatePhone} onChange={(e) => setAlternatePhone(e.target.value)} />
            <Input label="Emergency Contact" value={emergencyContact} onChange={(e) => setEmergencyContact(e.target.value)} />
          </div>
          <Input label="Notes" value={notes} onChange={(e) => setNotes(e.target.value)} />
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <Select label="Student Type" value={studentTypeId} onChange={(e) => setStudentTypeId(e.target.value)} options={studentTypes.map((t) => ({ value: t.id, label: t.name }))} required />
            <Select label="Class / Grade" value={classId} onChange={(e) => setClassId(e.target.value)} options={[{ value: '', label: 'Optional / N/A' }, ...classes.map((c) => ({ value: c.id, label: c.name }))]} />
            <Input label="School / College" value={schoolOrCollege} onChange={(e) => setSchoolOrCollege(e.target.value)} />
          </div>

          <div className="pt-2 border-t border-slate-100 dark:border-slate-800 space-y-3">
            <p className="text-xs font-semibold text-slate-600 dark:text-slate-300">
              Primary Guardian {requiresGuardian ? '(Required for School Students)' : '(Optional for Adult Coaching)'}
            </p>
            <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
              <Input label="Guardian Name" value={guardianName} onChange={(e) => setGuardianName(e.target.value)} required={requiresGuardian} />
              <Input label="Guardian Phone" value={guardianPhone} onChange={(e) => setGuardianPhone(e.target.value)} required={requiresGuardian} />
              <Select label="Relationship" value={relationshipId} onChange={(e) => setRelationshipId(e.target.value)} options={relationships.map((r) => ({ value: r.id, label: r.name }))} />
            </div>
          </div>

          <div className="pt-2 flex justify-end gap-2">
            <Button type="button" variant="outline" onClick={() => setModalOpen(false)}>Cancel</Button>
            <Button type="submit" variant="primary" isLoading={isSaving}>Create Student</Button>
          </div>
        </form>
      </Modal>
    </div>
  );
};

export default TuitionStudentsPage;
