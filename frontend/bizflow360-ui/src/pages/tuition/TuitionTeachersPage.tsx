import React, { useCallback, useEffect, useState } from 'react';
import { UserCheck, Plus, Search, Edit2, Trash2, RotateCcw, Loader2, AlertCircle } from 'lucide-react';
import { Button } from '../../components/common/Button';
import { Input } from '../../components/common/Input';
import { Card } from '../../components/common/Card';
import { Modal } from '../../components/common/Modal';
import { Badge } from '../../components/common/Badge';
import { Pagination } from '../../components/common/Pagination';
import { EmptyState } from '../../components/feedback/EmptyState';
import { ErrorState } from '../../components/feedback/ErrorState';
import { tuitionService } from '../../api/services/tuitionService';
import { useToast } from '../../context/ToastContext';
import type { TuitionTeacherDto } from '../../api/types/tuition';

export const TuitionTeachersPage: React.FC = () => {
  const { success, error: toastError } = useToast();
  const [teachers, setTeachers] = useState<TuitionTeacherDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const pageSize = 10;
  const [includeInactive, setIncludeInactive] = useState(false);
  const [searchInput, setSearchInput] = useState('');
  const [searchQuery, setSearchQuery] = useState('');
  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<TuitionTeacherDto | null>(null);
  const [teacherCode, setTeacherCode] = useState('');
  const [fullName, setFullName] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [email, setEmail] = useState('');
  const [qualification, setQualification] = useState('');
  const [specialization, setSpecialization] = useState('');
  const [joiningDate, setJoiningDate] = useState(new Date().toISOString().slice(0, 10));
  const [formError, setFormError] = useState<string | null>(null);
  const [isSaving, setIsSaving] = useState(false);

  const loadTeachers = useCallback(async (signal?: AbortSignal) => {
    setIsLoading(true);
    setLoadError(null);
    try {
      const res = await tuitionService.getTeachers({ includeInactive, search: searchQuery, page, pageSize }, signal);
      if (!res.success || !res.data) throw new Error(res.message || 'Failed to load teachers.');
      setTeachers(res.data.items);
      setTotalCount(res.data.totalCount);
    } catch (err: unknown) {
      if ((err as { isCanceled?: boolean })?.isCanceled) return;
      setLoadError(err instanceof Error ? err.message : 'Unable to load teachers.');
    } finally {
      setIsLoading(false);
    }
  }, [includeInactive, searchQuery, page]);

  useEffect(() => {
    const controller = new AbortController();
    void loadTeachers(controller.signal);
    return () => controller.abort();
  }, [loadTeachers]);

  const openModal = (t?: TuitionTeacherDto) => {
    setEditing(t ?? null);
    setTeacherCode(t?.teacherCode ?? '');
    setFullName(t?.fullName ?? '');
    setPhoneNumber(t?.phoneNumber ?? '');
    setEmail(t?.email ?? '');
    setQualification(t?.qualification ?? '');
    setSpecialization(t?.specialization ?? '');
    setJoiningDate(t?.joiningDate ?? new Date().toISOString().slice(0, 10));
    setFormError(null);
    setModalOpen(true);
  };

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    if (isSaving) return;
    setFormError(null);
    if (!teacherCode.trim() || !fullName.trim() || !phoneNumber.trim()) {
      setFormError('Teacher code, full name, and phone number are required.');
      return;
    }
    setIsSaving(true);
    try {
      const payload = {
        teacherCode: teacherCode.trim(),
        fullName: fullName.trim(),
        phoneNumber: phoneNumber.trim(),
        email: email.trim() || null,
        qualification: qualification.trim() || null,
        specialization: specialization.trim() || null,
        joiningDate,
      };
      const res = editing ? await tuitionService.updateTeacher(editing.id, payload) : await tuitionService.createTeacher(payload);
      if (!res.success) throw new Error(res.message || 'Save failed.');
      success(editing ? 'Teacher updated' : 'Teacher created', `${fullName.trim()} saved.`);
      setModalOpen(false);
      await loadTeachers();
    } catch (err: unknown) {
      setFormError(err instanceof Error ? err.message : 'Save failed.');
    } finally {
      setIsSaving(false);
    }
  };

  const handleDeactivate = async (t: TuitionTeacherDto) => {
    if (!window.confirm(`Deactivate teacher "${t.fullName}"?`)) return;
    try {
      const res = await tuitionService.softDeleteTeacher(t.id);
      if (!res.success) throw new Error(res.message || 'Failed.');
      success('Deactivated', `${t.fullName} marked inactive.`);
      await loadTeachers();
    } catch (err: unknown) {
      toastError('Action failed', err instanceof Error ? err.message : 'Unable to deactivate.');
    }
  };

  const handleRestore = async (t: TuitionTeacherDto) => {
    try {
      const res = await tuitionService.restoreTeacher(t.id);
      if (!res.success) throw new Error(res.message || 'Failed.');
      success('Restored', `${t.fullName} is active.`);
      await loadTeachers();
    } catch (err: unknown) {
      toastError('Restore failed', err instanceof Error ? err.message : 'Unable to restore.');
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-900 dark:text-slate-100 flex items-center gap-2.5"><UserCheck className="w-6 h-6 text-blue-600" />Teachers</h1>
          <p className="text-sm text-slate-500 mt-1">Manage faculty for School Tuition and Competitive Exam batches.</p>
        </div>
        <Button variant="primary" leftIcon={<Plus className="w-4 h-4" />} onClick={() => openModal()}>Add Teacher</Button>
      </div>

      <div className="flex flex-wrap items-center justify-between gap-3">
        <form onSubmit={(e) => { e.preventDefault(); setPage(1); setSearchQuery(searchInput.trim()); }} className="flex gap-2 w-full sm:w-80">
          <Input placeholder="Search name, code, phone..." value={searchInput} onChange={(e) => setSearchInput(e.target.value)} leftIcon={<Search className="w-4 h-4" />} />
          <Button type="submit" variant="outline">Search</Button>
        </form>
        <label className="flex items-center gap-2 text-xs"><input type="checkbox" checked={includeInactive} onChange={(e) => { setIncludeInactive(e.target.checked); setPage(1); }} />Show Inactive</label>
      </div>

      {loadError ? <ErrorState title="Unable to load teachers" message={loadError} onRetry={() => void loadTeachers()} /> : isLoading ? (
        <Card><div role="status" className="py-10 flex justify-center gap-2 text-slate-500"><Loader2 className="w-5 h-5 animate-spin text-blue-600" /><span>Loading...</span></div></Card>
      ) : teachers.length === 0 ? (
        <EmptyState title="No teachers found" description="Add faculty members to assign them to batches." actionLabel="Add Teacher" onAction={() => openModal()} />
      ) : (
        <div className="space-y-3">
          {teachers.map((t) => (
            <Card key={t.id}>
              <div className="flex items-center justify-between gap-3">
                <div>
                  <div className="flex items-center gap-2">
                    <span className="font-mono text-xs font-bold text-blue-600">{t.teacherCode}</span>
                    <h2 className="text-sm font-semibold">{t.fullName}</h2>
                    <Badge variant={t.status ? 'success' : 'danger'} size="sm">{t.status ? 'Active' : 'Inactive'}</Badge>
                  </div>
                  <p className="text-xs text-slate-500 mt-0.5">{t.phoneNumber}{t.specialization ? ` • ${t.specialization}` : ''}</p>
                </div>
                <div className="flex gap-1.5">
                  <Button size="sm" variant="outline" leftIcon={<Edit2 className="w-3.5 h-3.5" />} onClick={() => openModal(t)}>Edit</Button>
                  {t.status ? (
                    <Button size="sm" variant="ghost" leftIcon={<Trash2 className="w-3.5 h-3.5 text-rose-500" />} onClick={() => void handleDeactivate(t)}>Deactivate</Button>
                  ) : (
                    <Button size="sm" variant="outline" leftIcon={<RotateCcw className="w-3.5 h-3.5 text-emerald-600" />} onClick={() => void handleRestore(t)}>Restore</Button>
                  )}
                </div>
              </div>
            </Card>
          ))}
          <Pagination currentPage={page} totalPages={Math.max(1, Math.ceil(totalCount / pageSize))} totalItems={totalCount} pageSize={pageSize} onPageChange={setPage} />
        </div>
      )}

      <Modal isOpen={modalOpen} onClose={() => !isSaving && setModalOpen(false)} title={editing ? 'Edit Teacher' : 'Add Teacher'}>
        <form onSubmit={handleSave} className="space-y-4" noValidate>
          {formError && <div role="alert" className="p-3 rounded-xl bg-rose-50 border border-rose-200 flex gap-2 text-xs text-rose-700"><AlertCircle className="w-4 h-4 shrink-0" /><span>{formError}</span></div>}
          <div className="grid grid-cols-2 gap-3">
            <Input label="Teacher Code" value={teacherCode} onChange={(e) => setTeacherCode(e.target.value)} required />
            <Input label="Full Name" value={fullName} onChange={(e) => setFullName(e.target.value)} required />
          </div>
          <div className="grid grid-cols-2 gap-3">
            <Input label="Phone Number" value={phoneNumber} onChange={(e) => setPhoneNumber(e.target.value)} required />
            <Input label="Email" type="email" value={email} onChange={(e) => setEmail(e.target.value)} />
          </div>
          <div className="grid grid-cols-2 gap-3">
            <Input label="Qualification" value={qualification} onChange={(e) => setQualification(e.target.value)} />
            <Input label="Specialization" value={specialization} onChange={(e) => setSpecialization(e.target.value)} />
          </div>
          <Input label="Joining Date" type="date" value={joiningDate} onChange={(e) => setJoiningDate(e.target.value)} required />
          <div className="pt-2 flex justify-end gap-2">
            <Button type="button" variant="outline" onClick={() => setModalOpen(false)}>Cancel</Button>
            <Button type="submit" variant="primary" isLoading={isSaving}>Save</Button>
          </div>
        </form>
      </Modal>
    </div>
  );
};

export default TuitionTeachersPage;
