import React, { useCallback, useEffect, useState } from 'react';
import { Users, Plus, Search, Edit2, Trash2, RotateCcw, Loader2, AlertCircle } from 'lucide-react';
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
import type { TuitionGuardianDto } from '../../api/types/tuition';

export const TuitionGuardiansPage: React.FC = () => {
  const { success, error: toastError } = useToast();
  const [guardians, setGuardians] = useState<TuitionGuardianDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const pageSize = 10;
  const [includeInactive, setIncludeInactive] = useState(false);
  const [searchInput, setSearchInput] = useState('');
  const [searchQuery, setSearchQuery] = useState('');
  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<TuitionGuardianDto | null>(null);
  const [fullName, setFullName] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [email, setEmail] = useState('');
  const [occupation, setOccupation] = useState('');
  const [formError, setFormError] = useState<string | null>(null);
  const [isSaving, setIsSaving] = useState(false);

  const loadGuardians = useCallback(async (signal?: AbortSignal) => {
    setIsLoading(true);
    setLoadError(null);
    try {
      const res = await tuitionService.getGuardians({ includeInactive, search: searchQuery, page, pageSize }, signal);
      if (!res.success || !res.data) throw new Error(res.message || 'Failed to load guardians.');
      setGuardians(res.data.items);
      setTotalCount(res.data.totalCount);
    } catch (err: unknown) {
      if ((err as { isCanceled?: boolean })?.isCanceled) return;
      setLoadError(err instanceof Error ? err.message : 'Unable to load guardians.');
    } finally {
      setIsLoading(false);
    }
  }, [includeInactive, searchQuery, page]);

  useEffect(() => {
    const controller = new AbortController();
    void loadGuardians(controller.signal);
    return () => controller.abort();
  }, [loadGuardians]);

  const openModal = (g?: TuitionGuardianDto) => {
    setEditing(g ?? null);
    setFullName(g?.fullName ?? '');
    setPhoneNumber(g?.phoneNumber ?? '');
    setEmail(g?.email ?? '');
    setOccupation(g?.occupation ?? '');
    setFormError(null);
    setModalOpen(true);
  };

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    if (isSaving) return;
    setFormError(null);
    if (!fullName.trim() || !phoneNumber.trim()) {
      setFormError('Full name and phone number are required.');
      return;
    }
    setIsSaving(true);
    try {
      const payload = { fullName: fullName.trim(), phoneNumber: phoneNumber.trim(), email: email.trim() || null, occupation: occupation.trim() || null };
      const res = editing ? await tuitionService.updateGuardian(editing.id, payload) : await tuitionService.createGuardian(payload);
      if (!res.success) throw new Error(res.message || 'Save failed.');
      success(editing ? 'Guardian updated' : 'Guardian created', `${fullName.trim()} saved.`);
      setModalOpen(false);
      await loadGuardians();
    } catch (err: unknown) {
      setFormError(err instanceof Error ? err.message : 'Save failed.');
    } finally {
      setIsSaving(false);
    }
  };

  const handleDeactivate = async (g: TuitionGuardianDto) => {
    if (!window.confirm(`Deactivate guardian "${g.fullName}"?`)) return;
    try {
      const res = await tuitionService.softDeleteGuardian(g.id);
      if (!res.success) throw new Error(res.message || 'Failed.');
      success('Deactivated', `${g.fullName} marked inactive.`);
      await loadGuardians();
    } catch (err: unknown) {
      toastError('Action failed', err instanceof Error ? err.message : 'Unable to deactivate.');
    }
  };

  const handleRestore = async (g: TuitionGuardianDto) => {
    try {
      const res = await tuitionService.restoreGuardian(g.id);
      if (!res.success) throw new Error(res.message || 'Failed.');
      success('Restored', `${g.fullName} restored.`);
      await loadGuardians();
    } catch (err: unknown) {
      toastError('Restore failed', err instanceof Error ? err.message : 'Unable to restore.');
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-900 dark:text-slate-100 flex items-center gap-2.5"><Users className="w-6 h-6 text-blue-600" />Guardians</h1>
          <p className="text-sm text-slate-500 mt-1">Manage parent and guardian contacts.</p>
        </div>
        <Button variant="primary" leftIcon={<Plus className="w-4 h-4" />} onClick={() => openModal()}>Add Guardian</Button>
      </div>

      <div className="flex flex-wrap items-center justify-between gap-3">
        <form onSubmit={(e) => { e.preventDefault(); setPage(1); setSearchQuery(searchInput.trim()); }} className="flex gap-2 w-full sm:w-80">
          <Input placeholder="Search name or phone..." value={searchInput} onChange={(e) => setSearchInput(e.target.value)} leftIcon={<Search className="w-4 h-4" />} />
          <Button type="submit" variant="outline">Search</Button>
        </form>
        <label className="flex items-center gap-2 text-xs"><input type="checkbox" checked={includeInactive} onChange={(e) => { setIncludeInactive(e.target.checked); setPage(1); }} />Show Inactive</label>
      </div>

      {loadError ? <ErrorState title="Unable to load guardians" message={loadError} onRetry={() => void loadGuardians()} /> : isLoading ? (
        <Card><div role="status" className="py-10 flex justify-center gap-2 text-slate-500"><Loader2 className="w-5 h-5 animate-spin text-blue-600" /><span>Loading...</span></div></Card>
      ) : guardians.length === 0 ? (
        <EmptyState title="No guardians found" description="Add parents or guardians for school students." actionLabel="Add Guardian" onAction={() => openModal()} />
      ) : (
        <div className="space-y-3">
          {guardians.map((g) => (
            <Card key={g.id}>
              <div className="flex items-center justify-between gap-3">
                <div>
                  <div className="flex items-center gap-2"><h2 className="text-sm font-semibold">{g.fullName}</h2><Badge variant={g.status ? 'success' : 'danger'} size="sm">{g.status ? 'Active' : 'Inactive'}</Badge></div>
                  <p className="text-xs text-slate-500 mt-0.5">{g.phoneNumber}{g.occupation ? ` • ${g.occupation}` : ''}</p>
                </div>
                <div className="flex gap-1.5">
                  <Button size="sm" variant="outline" leftIcon={<Edit2 className="w-3.5 h-3.5" />} onClick={() => openModal(g)}>Edit</Button>
                  {g.status ? (
                    <Button size="sm" variant="ghost" leftIcon={<Trash2 className="w-3.5 h-3.5 text-rose-500" />} onClick={() => void handleDeactivate(g)}>Deactivate</Button>
                  ) : (
                    <Button size="sm" variant="outline" leftIcon={<RotateCcw className="w-3.5 h-3.5 text-emerald-600" />} onClick={() => void handleRestore(g)}>Restore</Button>
                  )}
                </div>
              </div>
            </Card>
          ))}
          <Pagination currentPage={page} totalPages={Math.max(1, Math.ceil(totalCount / pageSize))} totalItems={totalCount} pageSize={pageSize} onPageChange={setPage} />
        </div>
      )}

      <Modal isOpen={modalOpen} onClose={() => !isSaving && setModalOpen(false)} title={editing ? 'Edit Guardian' : 'Add Guardian'}>
        <form onSubmit={handleSave} className="space-y-4" noValidate>
          {formError && <div role="alert" className="p-3 rounded-xl bg-rose-50 border border-rose-200 flex gap-2 text-xs text-rose-700"><AlertCircle className="w-4 h-4 shrink-0" /><span>{formError}</span></div>}
          <Input label="Full Name" value={fullName} onChange={(e) => setFullName(e.target.value)} required />
          <Input label="Phone Number" value={phoneNumber} onChange={(e) => setPhoneNumber(e.target.value)} required />
          <Input label="Email" type="email" value={email} onChange={(e) => setEmail(e.target.value)} />
          <Input label="Occupation" value={occupation} onChange={(e) => setOccupation(e.target.value)} />
          <div className="pt-2 flex justify-end gap-2">
            <Button type="button" variant="outline" onClick={() => setModalOpen(false)}>Cancel</Button>
            <Button type="submit" variant="primary" isLoading={isSaving}>Save</Button>
          </div>
        </form>
      </Modal>
    </div>
  );
};

export default TuitionGuardiansPage;
