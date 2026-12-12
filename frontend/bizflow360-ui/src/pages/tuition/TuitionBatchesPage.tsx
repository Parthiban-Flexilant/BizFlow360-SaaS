import React, { useCallback, useEffect, useState } from 'react';
import { Layers, Plus, Search, Edit2, Trash2, RotateCcw, Loader2, AlertCircle } from 'lucide-react';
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
import type { TuitionBatchDto, TuitionBranchDto, TuitionCourseDto, TuitionMasterDto, TuitionTeacherDto } from '../../api/types/tuition';

export const TuitionBatchesPage: React.FC = () => {
  const { success, error: toastError } = useToast();
  const [batches, setBatches] = useState<TuitionBatchDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const pageSize = 10;
  const [includeInactive, setIncludeInactive] = useState(false);
  const [searchInput, setSearchInput] = useState('');
  const [searchQuery, setSearchQuery] = useState('');

  const [courses, setCourses] = useState<TuitionCourseDto[]>([]);
  const [years, setYears] = useState<TuitionMasterDto[]>([]);
  const [batchTypes, setBatchTypes] = useState<TuitionMasterDto[]>([]);
  const [teachers, setTeachers] = useState<TuitionTeacherDto[]>([]);
  const [branches, setBranches] = useState<TuitionBranchDto[]>([]);

  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<TuitionBatchDto | null>(null);
  const [batchCode, setBatchCode] = useState('');
  const [batchName, setBatchName] = useState('');
  const [courseId, setCourseId] = useState('');
  const [academicYearId, setAcademicYearId] = useState('');
  const [batchTypeId, setBatchTypeId] = useState('');
  const [primaryTeacherId, setPrimaryTeacherId] = useState('');
  const [branchId, setBranchId] = useState('');
  const [startDate, setStartDate] = useState(new Date().toISOString().slice(0, 10));
  const [scheduleSummary, setScheduleSummary] = useState('');
  const [maxCapacity, setMaxCapacity] = useState('30');
  const [formError, setFormError] = useState<string | null>(null);
  const [isSaving, setIsSaving] = useState(false);

  useEffect(() => {
    const controller = new AbortController();
    Promise.all([
      tuitionService.getCourses({ includeInactive: false, page: 1, pageSize: 100 }, controller.signal),
      tuitionService.getMasters('academic-years', { includeInactive: false }, controller.signal),
      tuitionService.getMasters('batch-types', { includeInactive: false }, controller.signal),
      tuitionService.getTeachers({ includeInactive: false, page: 1, pageSize: 100 }, controller.signal),
      tuitionService.getBranches(controller.signal),
    ]).then(([c, y, bt, t, b]) => {
      if (c.success && c.data) setCourses(c.data.items);
      if (y.success && y.data) setYears(y.data);
      if (bt.success && bt.data) setBatchTypes(bt.data);
      if (t.success && t.data) setTeachers(t.data.items);
      if (b.success && b.data) setBranches(b.data);
    }).catch(() => {});
    return () => controller.abort();
  }, []);

  const loadBatches = useCallback(async (signal?: AbortSignal) => {
    setIsLoading(true);
    setLoadError(null);
    try {
      const res = await tuitionService.getBatches({ includeInactive, search: searchQuery, page, pageSize }, signal);
      if (!res.success || !res.data) throw new Error(res.message || 'Failed to load batches.');
      setBatches(res.data.items);
      setTotalCount(res.data.totalCount);
    } catch (err: unknown) {
      if ((err as { isCanceled?: boolean })?.isCanceled) return;
      setLoadError(err instanceof Error ? err.message : 'Unable to load batches.');
    } finally {
      setIsLoading(false);
    }
  }, [includeInactive, searchQuery, page]);

  useEffect(() => {
    const controller = new AbortController();
    void loadBatches(controller.signal);
    return () => controller.abort();
  }, [loadBatches]);

  const openModal = (b?: TuitionBatchDto) => {
    setEditing(b ?? null);
    setBatchCode(b?.batchCode ?? '');
    setBatchName(b?.batchName ?? '');
    setCourseId(b?.courseId ?? courses[0]?.id ?? '');
    setAcademicYearId(b?.academicYearId ?? years[0]?.id ?? '');
    setBatchTypeId(b?.batchTypeId ?? batchTypes[0]?.id ?? '');
    setPrimaryTeacherId(b?.primaryTeacherId ?? '');
    setBranchId(b?.branchId ?? branches[0]?.id ?? '');
    setStartDate(b?.startDate ?? new Date().toISOString().slice(0, 10));
    setScheduleSummary(b?.scheduleSummary ?? '');
    setMaxCapacity(b ? String(b.maxCapacity) : '30');
    setFormError(null);
    setModalOpen(true);
  };

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    if (isSaving) return;
    setFormError(null);
    if (!batchCode.trim() || !batchName.trim() || !courseId || !academicYearId || !batchTypeId || !branchId) {
      setFormError('Batch code, name, course, academic year, batch type, and branch are required.');
      return;
    }
    setIsSaving(true);
    try {
      const payload = {
        batchCode: batchCode.trim(),
        batchName: batchName.trim(),
        courseId,
        academicYearId,
        batchTypeId,
        primaryTeacherId: primaryTeacherId || null,
        branchId,
        startDate,
        scheduleSummary: scheduleSummary.trim() || null,
        maxCapacity: Number(maxCapacity) || 30,
      };
      const res = editing ? await tuitionService.updateBatch(editing.id, payload) : await tuitionService.createBatch(payload);
      if (!res.success) throw new Error(res.message || 'Save failed.');
      success(editing ? 'Batch updated' : 'Batch created', `${batchName.trim()} saved.`);
      setModalOpen(false);
      await loadBatches();
    } catch (err: unknown) {
      setFormError(err instanceof Error ? err.message : 'Save failed.');
    } finally {
      setIsSaving(false);
    }
  };

  const handleDeactivate = async (b: TuitionBatchDto) => {
    if (!window.confirm(`Deactivate batch "${b.batchName}"?`)) return;
    try {
      const res = await tuitionService.softDeleteBatch(b.id);
      if (!res.success) throw new Error(res.message || 'Failed.');
      success('Deactivated', `${b.batchName} marked inactive.`);
      await loadBatches();
    } catch (err: unknown) {
      toastError('Action failed', err instanceof Error ? err.message : 'Unable to deactivate.');
    }
  };

  const handleRestore = async (b: TuitionBatchDto) => {
    try {
      const res = await tuitionService.restoreBatch(b.id);
      if (!res.success) throw new Error(res.message || 'Failed.');
      success('Restored', `${b.batchName} is active.`);
      await loadBatches();
    } catch (err: unknown) {
      toastError('Restore failed', err instanceof Error ? err.message : 'Unable to restore.');
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-900 dark:text-slate-100 flex items-center gap-2.5"><Layers className="w-6 h-6 text-blue-600" />Batches</h1>
          <p className="text-sm text-slate-500 mt-1">Schedule course batches by academic year, branch, and faculty.</p>
        </div>
        <Button variant="primary" leftIcon={<Plus className="w-4 h-4" />} onClick={() => openModal()}>Add Batch</Button>
      </div>

      <div className="flex flex-wrap items-center justify-between gap-3">
        <form onSubmit={(e) => { e.preventDefault(); setPage(1); setSearchQuery(searchInput.trim()); }} className="flex gap-2 w-full sm:w-80">
          <Input placeholder="Search batch name or code..." value={searchInput} onChange={(e) => setSearchInput(e.target.value)} leftIcon={<Search className="w-4 h-4" />} />
          <Button type="submit" variant="outline">Search</Button>
        </form>
        <label className="flex items-center gap-2 text-xs"><input type="checkbox" checked={includeInactive} onChange={(e) => { setIncludeInactive(e.target.checked); setPage(1); }} />Show Inactive</label>
      </div>

      {loadError ? <ErrorState title="Unable to load batches" message={loadError} onRetry={() => void loadBatches()} /> : isLoading ? (
        <Card><div role="status" className="py-10 flex justify-center gap-2 text-slate-500"><Loader2 className="w-5 h-5 animate-spin text-blue-600" /><span>Loading...</span></div></Card>
      ) : batches.length === 0 ? (
        <EmptyState title="No batches found" description="Create batches under your courses to enroll students." actionLabel="Add Batch" onAction={() => openModal()} />
      ) : (
        <div className="space-y-3">
          {batches.map((b) => (
            <Card key={b.id}>
              <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
                <div>
                  <div className="flex items-center gap-2 flex-wrap">
                    <span className="font-mono text-xs font-bold text-blue-600">{b.batchCode}</span>
                    <h2 className="text-sm font-semibold">{b.batchName}</h2>
                    <Badge variant="brand" size="sm">{b.courseName}</Badge>
                    <Badge variant="neutral" size="sm">{b.academicYearName}</Badge>
                    <Badge variant={b.status ? 'success' : 'danger'} size="sm">{b.status ? 'Active' : 'Inactive'}</Badge>
                  </div>
                  <p className="text-xs text-slate-500 mt-1">
                    {b.branchName} • {b.batchTypeName} • Seats: {b.activeEnrollmentCount}/{b.maxCapacity}
                    {b.primaryTeacherName ? ` • Faculty: ${b.primaryTeacherName}` : ''}
                  </p>
                </div>
                <div className="flex gap-1.5">
                  <Button size="sm" variant="outline" leftIcon={<Edit2 className="w-3.5 h-3.5" />} onClick={() => openModal(b)}>Edit</Button>
                  {b.status ? (
                    <Button size="sm" variant="ghost" leftIcon={<Trash2 className="w-3.5 h-3.5 text-rose-500" />} onClick={() => void handleDeactivate(b)}>Deactivate</Button>
                  ) : (
                    <Button size="sm" variant="outline" leftIcon={<RotateCcw className="w-3.5 h-3.5 text-emerald-600" />} onClick={() => void handleRestore(b)}>Restore</Button>
                  )}
                </div>
              </div>
            </Card>
          ))}
          <Pagination currentPage={page} totalPages={Math.max(1, Math.ceil(totalCount / pageSize))} totalItems={totalCount} pageSize={pageSize} onPageChange={setPage} />
        </div>
      )}

      <Modal isOpen={modalOpen} onClose={() => !isSaving && setModalOpen(false)} title={editing ? 'Edit Batch' : 'Add Batch'} size="lg">
        <form onSubmit={handleSave} className="space-y-4" noValidate>
          {formError && <div role="alert" className="p-3 rounded-xl bg-rose-50 border border-rose-200 flex gap-2 text-xs text-rose-700"><AlertCircle className="w-4 h-4 shrink-0" /><span>{formError}</span></div>}
          <div className="grid grid-cols-2 gap-3">
            <Input label="Batch Code" value={batchCode} onChange={(e) => setBatchCode(e.target.value)} required />
            <Input label="Batch Name" value={batchName} onChange={(e) => setBatchName(e.target.value)} required />
          </div>
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <Select label="Course" value={courseId} onChange={(e) => setCourseId(e.target.value)} options={courses.map((c) => ({ value: c.id, label: c.courseName }))} required />
            <Select label="Academic Year" value={academicYearId} onChange={(e) => setAcademicYearId(e.target.value)} options={years.map((y) => ({ value: y.id, label: y.name }))} required />
            <Select label="Batch Type" value={batchTypeId} onChange={(e) => setBatchTypeId(e.target.value)} options={batchTypes.map((bt) => ({ value: bt.id, label: bt.name }))} required />
          </div>
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <Select label="Branch" value={branchId} onChange={(e) => setBranchId(e.target.value)} options={branches.map((b) => ({ value: b.id, label: b.name }))} required />
            <Select label="Primary Teacher" value={primaryTeacherId} onChange={(e) => setPrimaryTeacherId(e.target.value)} options={[{ value: '', label: 'Optional' }, ...teachers.map((t) => ({ value: t.id, label: t.fullName }))]} />
            <Input label="Max Capacity" type="number" value={maxCapacity} onChange={(e) => setMaxCapacity(e.target.value)} required />
          </div>
          <div className="grid grid-cols-2 gap-3">
            <Input label="Start Date" type="date" value={startDate} onChange={(e) => setStartDate(e.target.value)} required />
            <Input label="Schedule Summary" value={scheduleSummary} onChange={(e) => setScheduleSummary(e.target.value)} placeholder="e.g. Mon–Fri 6–8 PM" />
          </div>
          <div className="pt-2 flex justify-end gap-2">
            <Button type="button" variant="outline" onClick={() => setModalOpen(false)}>Cancel</Button>
            <Button type="submit" variant="primary" isLoading={isSaving}>Save Batch</Button>
          </div>
        </form>
      </Modal>
    </div>
  );
};

export default TuitionBatchesPage;
