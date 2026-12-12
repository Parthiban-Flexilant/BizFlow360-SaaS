import React, { useCallback, useEffect, useState } from 'react';
import { Sliders, Plus, Search, Edit2, RotateCcw, Trash2, Sparkles, Loader2, AlertCircle } from 'lucide-react';
import { Button } from '../../components/common/Button';
import { Input } from '../../components/common/Input';
import { Select } from '../../components/common/Select';
import { Card } from '../../components/common/Card';
import { Modal } from '../../components/common/Modal';
import { Badge } from '../../components/common/Badge';
import { EmptyState } from '../../components/feedback/EmptyState';
import { ErrorState } from '../../components/feedback/ErrorState';
import { tuitionService } from '../../api/services/tuitionService';
import { useToast } from '../../context/ToastContext';
import type { TuitionMasterDto, TuitionMasterType } from '../../api/types/tuition';

const MASTER_OPTIONS: Array<{ value: TuitionMasterType; label: string }> = [
  { value: 'subjects', label: 'Subjects' },
  { value: 'course-categories', label: 'Course Categories' },
  { value: 'course-levels', label: 'Course Levels' },
  { value: 'classes', label: 'Classes / Grades' },
  { value: 'academic-years', label: 'Academic Years' },
  { value: 'batch-types', label: 'Batch Types' },
  { value: 'fee-types', label: 'Fee Types' },
  { value: 'payment-methods', label: 'Payment Methods' },
  { value: 'exam-types', label: 'Exam Types' },
  { value: 'grade-scales', label: 'Grade Scales' },
  { value: 'guardian-relationships', label: 'Guardian Relationships' },
  { value: 'student-types', label: 'Student Types' },
  { value: 'attendance-statuses', label: 'Attendance Statuses' },
];

export const TuitionMastersPage: React.FC<{ defaultMaster?: TuitionMasterType; title?: string }> = ({
  defaultMaster = 'course-categories',
  title = 'Master Settings',
}) => {
  const { success, error: toastError } = useToast();
  const [masterType, setMasterType] = useState<TuitionMasterType>(defaultMaster);
  const [items, setItems] = useState<TuitionMasterDto[]>([]);
  const [includeInactive, setIncludeInactive] = useState(true);
  const [searchInput, setSearchInput] = useState('');
  const [searchQuery, setSearchQuery] = useState('');
  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [isSeeding, setIsSeeding] = useState(false);

  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<TuitionMasterDto | null>(null);
  const [name, setName] = useState('');
  const [code, setCode] = useState('');
  const [displayOrder, setDisplayOrder] = useState('0');
  const [startDate, setStartDate] = useState('');
  const [endDate, setEndDate] = useState('');
  const [isCurrent, setIsCurrent] = useState(false);
  const [minPct, setMinPct] = useState('0');
  const [maxPct, setMaxPct] = useState('100');
  const [requiresGuardian, setRequiresGuardian] = useState(false);
  const [countsAsPresent, setCountsAsPresent] = useState(true);
  const [formError, setFormError] = useState<string | null>(null);
  const [isSaving, setIsSaving] = useState(false);

  useEffect(() => {
    setMasterType(defaultMaster);
  }, [defaultMaster]);

  const loadItems = useCallback(async (signal?: AbortSignal) => {
    setIsLoading(true);
    setLoadError(null);
    try {
      const res = await tuitionService.getMasters(masterType, { includeInactive, search: searchQuery }, signal);
      if (!res.success || !res.data) throw new Error(res.message || 'Failed to load master records.');
      setItems(res.data);
    } catch (err: unknown) {
      if ((err as { isCanceled?: boolean })?.isCanceled) return;
      setLoadError(err instanceof Error ? err.message : 'Unable to load master records.');
    } finally {
      setIsLoading(false);
    }
  }, [masterType, includeInactive, searchQuery]);

  useEffect(() => {
    const controller = new AbortController();
    void loadItems(controller.signal);
    return () => controller.abort();
  }, [loadItems]);

  const handleSeedDefaults = async () => {
    setIsSeeding(true);
    try {
      const res = await tuitionService.seedDefaultMasters();
      if (!res.success) throw new Error(res.message || 'Seeding failed.');
      success('Defaults seeded', 'Initial tuition master records have been populated.');
      await loadItems();
    } catch (err: unknown) {
      toastError('Seed failed', err instanceof Error ? err.message : 'Unable to seed defaults.');
    } finally {
      setIsSeeding(false);
    }
  };

  const openAdd = () => {
    setEditing(null);
    setName('');
    setCode('');
    setDisplayOrder('0');
    setStartDate('');
    setEndDate('');
    setIsCurrent(false);
    setMinPct('0');
    setMaxPct('100');
    setRequiresGuardian(false);
    setCountsAsPresent(true);
    setFormError(null);
    setModalOpen(true);
  };

  const openEdit = (item: TuitionMasterDto) => {
    setEditing(item);
    setName(item.name);
    setCode(item.code ?? '');
    setDisplayOrder(String(item.displayOrder));
    setStartDate(item.startDate ?? '');
    setEndDate(item.endDate ?? '');
    setIsCurrent(Boolean(item.isCurrent));
    setMinPct(item.minPercentage != null ? String(item.minPercentage) : '0');
    setMaxPct(item.maxPercentage != null ? String(item.maxPercentage) : '100');
    setRequiresGuardian(Boolean(item.requiresGuardian));
    setCountsAsPresent(item.countsAsPresent ?? true);
    setFormError(null);
    setModalOpen(true);
  };

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    if (isSaving) return;
    setFormError(null);

    if (!name.trim()) {
      setFormError('Name is required.');
      return;
    }

    if (masterType === 'academic-years' && (!startDate || !endDate)) {
      setFormError('Start date and end date are required for academic years.');
      return;
    }

    setIsSaving(true);
    try {
      const payload = {
        name: name.trim(),
        code: code.trim() || null,
        displayOrder: Number(displayOrder) || 0,
        startDate: masterType === 'academic-years' ? startDate : null,
        endDate: masterType === 'academic-years' ? endDate : null,
        isCurrent: masterType === 'academic-years' ? isCurrent : null,
        minPercentage: masterType === 'grade-scales' ? Number(minPct) : null,
        maxPercentage: masterType === 'grade-scales' ? Number(maxPct) : null,
        requiresGuardian: masterType === 'student-types' ? requiresGuardian : null,
        countsAsPresent: masterType === 'attendance-statuses' ? countsAsPresent : null,
      };
      const res = editing
        ? await tuitionService.updateMaster(masterType, editing.id, payload)
        : await tuitionService.createMaster(masterType, payload);
      if (!res.success) throw new Error(res.message || 'Save failed.');
      success(editing ? 'Master updated' : 'Master created', `${name.trim()} saved.`);
      setModalOpen(false);
      await loadItems();
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Failed to save master record.';
      setFormError(msg);
      toastError('Save failed', msg);
    } finally {
      setIsSaving(false);
    }
  };

  const handleDeactivate = async (item: TuitionMasterDto) => {
    if (!window.confirm(`Deactivate "${item.name}"? Inactive records cannot be selected for new records.`)) return;
    try {
      const res = await tuitionService.softDeleteMaster(masterType, item.id);
      if (!res.success) throw new Error(res.message || 'Deactivation failed.');
      success('Deactivated', `${item.name} is now inactive.`);
      await loadItems();
    } catch (err: unknown) {
      toastError('Deactivation failed', err instanceof Error ? err.message : 'Unable to deactivate.');
    }
  };

  const handleRestore = async (item: TuitionMasterDto) => {
    try {
      const res = await tuitionService.restoreMaster(masterType, item.id);
      if (!res.success) throw new Error(res.message || 'Restore failed.');
      success('Restored', `${item.name} is now active.`);
      await loadItems();
    } catch (err: unknown) {
      toastError('Restore failed', err instanceof Error ? err.message : 'Unable to restore.');
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold tracking-tight text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
            <Sliders className="w-6 h-6 text-blue-600" />
            {title}
          </h1>
          <p className="text-sm text-slate-500 dark:text-slate-400 mt-1">
            Database-driven master data for School Tuition &amp; Competitive Coaching.
          </p>
        </div>
        <div className="flex flex-wrap gap-2">
          <Button variant="outline" leftIcon={<Sparkles className="w-4 h-4" />} isLoading={isSeeding} onClick={() => void handleSeedDefaults()}>
            Seed Defaults
          </Button>
          <Button variant="primary" leftIcon={<Plus className="w-4 h-4" />} onClick={openAdd}>
            Add Record
          </Button>
        </div>
      </div>

      <div className="flex flex-col lg:flex-row lg:items-end justify-between gap-3">
        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 w-full lg:w-auto">
          <Select
            label="Master Category"
            value={masterType}
            onChange={(e) => setMasterType(e.target.value as TuitionMasterType)}
            options={MASTER_OPTIONS}
          />
          <label className="flex items-center gap-2 text-xs font-medium text-slate-600 dark:text-slate-300 pt-5 cursor-pointer">
            <input type="checkbox" checked={includeInactive} onChange={(e) => setIncludeInactive(e.target.checked)} />
            Show Inactive (Soft Deleted)
          </label>
        </div>

        <form
          onSubmit={(e) => {
            e.preventDefault();
            setSearchQuery(searchInput.trim());
          }}
          className="flex gap-2 w-full lg:w-80"
        >
          <Input placeholder="Search name or code..." value={searchInput} onChange={(e) => setSearchInput(e.target.value)} leftIcon={<Search className="w-4 h-4" />} />
          <Button type="submit" variant="outline">Search</Button>
        </form>
      </div>

      {loadError ? (
        <ErrorState title="Unable to load master records" message={loadError} onRetry={() => void loadItems()} />
      ) : isLoading ? (
        <Card><div role="status" className="py-10 flex justify-center gap-2 text-slate-500"><Loader2 className="w-5 h-5 animate-spin text-blue-600" /><span className="text-sm">Loading...</span></div></Card>
      ) : items.length === 0 ? (
        <EmptyState title="No master records found" description="Click 'Seed Defaults' to populate standard School & Competitive masters, or add one manually." actionLabel="Add Record" onAction={openAdd} />
      ) : (
        <div className="grid grid-cols-1 md:grid-cols-2 gap-3">
          {items.map((item) => (
            <Card key={item.id} className="bg-white dark:bg-slate-900 border-slate-200/90 dark:border-slate-800">
              <div className="flex items-start justify-between gap-3">
                <div>
                  <div className="flex items-center gap-2">
                    <h2 className="text-sm font-semibold text-slate-900 dark:text-slate-100">{item.name}</h2>
                    <Badge variant={item.status ? 'success' : 'neutral'} size="sm">{item.status ? 'Active' : 'Inactive'}</Badge>
                  </div>
                  <p className="text-xs text-slate-500 mt-1">
                    {item.code ? `Code: ${item.code} • ` : ''}Order: {item.displayOrder}
                    {item.startDate && item.endDate ? ` • ${item.startDate} to ${item.endDate}` : ''}
                    {item.minPercentage != null && item.maxPercentage != null ? ` • ${item.minPercentage}%–${item.maxPercentage}%` : ''}
                    {item.requiresGuardian != null ? ` • Guardian Required: ${item.requiresGuardian ? 'Yes' : 'No'}` : ''}
                  </p>
                </div>
                <div className="flex items-center gap-1.5 shrink-0">
                  <Button size="sm" variant="outline" leftIcon={<Edit2 className="w-3.5 h-3.5" />} onClick={() => openEdit(item)}>Edit</Button>
                  {item.status ? (
                    <Button size="sm" variant="ghost" leftIcon={<Trash2 className="w-3.5 h-3.5 text-rose-500" />} onClick={() => void handleDeactivate(item)}>Deactivate</Button>
                  ) : (
                    <Button size="sm" variant="outline" leftIcon={<RotateCcw className="w-3.5 h-3.5 text-emerald-600" />} onClick={() => void handleRestore(item)}>Restore</Button>
                  )}
                </div>
              </div>
            </Card>
          ))}
        </div>
      )}

      <Modal isOpen={modalOpen} onClose={() => !isSaving && setModalOpen(false)} title={editing ? 'Edit Master Record' : 'Add Master Record'}>
        <form onSubmit={handleSave} className="space-y-4" noValidate>
          {formError && (
            <div role="alert" className="p-3 rounded-xl bg-rose-50 border border-rose-200 flex gap-2 text-xs text-rose-700">
              <AlertCircle className="w-4 h-4 shrink-0" /><span>{formError}</span>
            </div>
          )}
          <Input label="Name" value={name} onChange={(e) => setName(e.target.value)} required />
          <div className="grid grid-cols-2 gap-3">
            <Input label="Code" value={code} onChange={(e) => setCode(e.target.value)} placeholder="Optional" />
            <Input label="Display Order" type="number" value={displayOrder} onChange={(e) => setDisplayOrder(e.target.value)} />
          </div>
          {masterType === 'academic-years' && (
            <div className="space-y-3">
              <div className="grid grid-cols-2 gap-3">
                <Input label="Start Date" type="date" value={startDate} onChange={(e) => setStartDate(e.target.value)} required />
                <Input label="End Date" type="date" value={endDate} onChange={(e) => setEndDate(e.target.value)} required />
              </div>
              <label className="flex items-center gap-2 text-xs"><input type="checkbox" checked={isCurrent} onChange={(e) => setIsCurrent(e.target.checked)} />Current Academic Year</label>
            </div>
          )}
          {masterType === 'grade-scales' && (
            <div className="grid grid-cols-2 gap-3">
              <Input label="Min %" type="number" step="0.01" value={minPct} onChange={(e) => setMinPct(e.target.value)} />
              <Input label="Max %" type="number" step="0.01" value={maxPct} onChange={(e) => setMaxPct(e.target.value)} />
            </div>
          )}
          {masterType === 'student-types' && (
            <label className="flex items-center gap-2 text-xs"><input type="checkbox" checked={requiresGuardian} onChange={(e) => setRequiresGuardian(e.target.checked)} />Requires Guardian (School Students)</label>
          )}
          {masterType === 'attendance-statuses' && (
            <label className="flex items-center gap-2 text-xs"><input type="checkbox" checked={countsAsPresent} onChange={(e) => setCountsAsPresent(e.target.checked)} />Counts As Present</label>
          )}
          <div className="pt-2 flex justify-end gap-2">
            <Button type="button" variant="outline" onClick={() => setModalOpen(false)}>Cancel</Button>
            <Button type="submit" variant="primary" isLoading={isSaving}>Save</Button>
          </div>
        </form>
      </Modal>
    </div>
  );
};

export default TuitionMastersPage;
