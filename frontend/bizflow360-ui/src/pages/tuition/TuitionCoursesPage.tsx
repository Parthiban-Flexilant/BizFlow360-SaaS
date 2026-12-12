import React, { useCallback, useEffect, useState } from 'react';
import { BookOpen, Plus, Search, Edit2, Trash2, RotateCcw, Loader2, AlertCircle } from 'lucide-react';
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
import type { TuitionCourseDto, TuitionMasterDto } from '../../api/types/tuition';

export const TuitionCoursesPage: React.FC = () => {
  const { success, error: toastError } = useToast();
  const [courses, setCourses] = useState<TuitionCourseDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const pageSize = 10;
  const [includeInactive, setIncludeInactive] = useState(false);
  const [searchInput, setSearchInput] = useState('');
  const [searchQuery, setSearchQuery] = useState('');
  const [filterCatId, setFilterCatId] = useState('');

  const [categories, setCategories] = useState<TuitionMasterDto[]>([]);
  const [levels, setLevels] = useState<TuitionMasterDto[]>([]);
  const [classes, setClasses] = useState<TuitionMasterDto[]>([]);
  const [subjects, setSubjects] = useState<TuitionMasterDto[]>([]);

  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<TuitionCourseDto | null>(null);
  const [courseCode, setCourseCode] = useState('');
  const [courseName, setCourseName] = useState('');
  const [categoryId, setCategoryId] = useState('');
  const [levelId, setLevelId] = useState('');
  const [classId, setClassId] = useState('');
  const [defaultFee, setDefaultFee] = useState('0');
  const [selectedSubjectIds, setSelectedSubjectIds] = useState<string[]>([]);
  const [formError, setFormError] = useState<string | null>(null);
  const [isSaving, setIsSaving] = useState(false);

  useEffect(() => {
    const controller = new AbortController();
    Promise.all([
      tuitionService.getMasters('course-categories', { includeInactive: false }, controller.signal),
      tuitionService.getMasters('course-levels', { includeInactive: false }, controller.signal),
      tuitionService.getMasters('classes', { includeInactive: false }, controller.signal),
      tuitionService.getMasters('subjects', { includeInactive: false }, controller.signal),
    ]).then(([cat, lvl, cls, sub]) => {
      if (cat.success && cat.data) setCategories(cat.data);
      if (lvl.success && lvl.data) setLevels(lvl.data);
      if (cls.success && cls.data) setClasses(cls.data);
      if (sub.success && sub.data) setSubjects(sub.data);
    }).catch(() => {});
    return () => controller.abort();
  }, []);

  const loadCourses = useCallback(async (signal?: AbortSignal) => {
    setIsLoading(true);
    setLoadError(null);
    try {
      const res = await tuitionService.getCourses(
        { includeInactive, search: searchQuery, categoryId: filterCatId || undefined, page, pageSize },
        signal
      );
      if (!res.success || !res.data) throw new Error(res.message || 'Failed to load courses.');
      setCourses(res.data.items);
      setTotalCount(res.data.totalCount);
    } catch (err: unknown) {
      if ((err as { isCanceled?: boolean })?.isCanceled) return;
      setLoadError(err instanceof Error ? err.message : 'Unable to load courses.');
    } finally {
      setIsLoading(false);
    }
  }, [includeInactive, searchQuery, filterCatId, page]);

  useEffect(() => {
    const controller = new AbortController();
    void loadCourses(controller.signal);
    return () => controller.abort();
  }, [loadCourses]);

  const openModal = (c?: TuitionCourseDto) => {
    setEditing(c ?? null);
    setCourseCode(c?.courseCode ?? '');
    setCourseName(c?.courseName ?? '');
    setCategoryId(c?.categoryId ?? categories[0]?.id ?? '');
    setLevelId(c?.levelId ?? levels[0]?.id ?? '');
    setClassId(c?.classId ?? '');
    setDefaultFee(c ? String(c.defaultMonthlyFee) : '0');
    setSelectedSubjectIds(c ? c.subjects.map((s) => s.subjectId) : []);
    setFormError(null);
    setModalOpen(true);
  };

  const toggleSubject = (id: string) => {
    setSelectedSubjectIds((prev) => (prev.includes(id) ? prev.filter((x) => x !== id) : [...prev, id]));
  };

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    if (isSaving) return;
    setFormError(null);
    if (!courseCode.trim() || !courseName.trim() || !categoryId || !levelId) {
      setFormError('Course code, name, category, and level are required.');
      return;
    }
    setIsSaving(true);
    try {
      const payload = {
        courseCode: courseCode.trim(),
        courseName: courseName.trim(),
        categoryId,
        levelId,
        classId: classId || null,
        defaultMonthlyFee: Number(defaultFee) || 0,
        subjectIds: selectedSubjectIds,
      };
      const res = editing ? await tuitionService.updateCourse(editing.id, payload) : await tuitionService.createCourse(payload);
      if (!res.success) throw new Error(res.message || 'Save failed.');
      success(editing ? 'Course updated' : 'Course created', `${courseName.trim()} saved.`);
      setModalOpen(false);
      await loadCourses();
    } catch (err: unknown) {
      setFormError(err instanceof Error ? err.message : 'Save failed.');
    } finally {
      setIsSaving(false);
    }
  };

  const handleDeactivate = async (c: TuitionCourseDto) => {
    if (!window.confirm(`Deactivate course "${c.courseName}"?`)) return;
    try {
      const res = await tuitionService.softDeleteCourse(c.id);
      if (!res.success) throw new Error(res.message || 'Failed.');
      success('Deactivated', `${c.courseName} marked inactive.`);
      await loadCourses();
    } catch (err: unknown) {
      toastError('Action failed', err instanceof Error ? err.message : 'Unable to deactivate.');
    }
  };

  const handleRestore = async (c: TuitionCourseDto) => {
    try {
      const res = await tuitionService.restoreCourse(c.id);
      if (!res.success) throw new Error(res.message || 'Failed.');
      success('Restored', `${c.courseName} is active.`);
      await loadCourses();
    } catch (err: unknown) {
      toastError('Restore failed', err instanceof Error ? err.message : 'Unable to restore.');
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-900 dark:text-slate-100 flex items-center gap-2.5"><BookOpen className="w-6 h-6 text-blue-600" />Courses</h1>
          <p className="text-sm text-slate-500 mt-1">Configure School Tuition and Competitive Exam courses with mapped subjects.</p>
        </div>
        <Button variant="primary" leftIcon={<Plus className="w-4 h-4" />} onClick={() => openModal()}>Add Course</Button>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-3 gap-3 items-end">
        <Select label="Category" value={filterCatId} onChange={(e) => { setFilterCatId(e.target.value); setPage(1); }} options={[{ value: '', label: 'All Categories' }, ...categories.map((c) => ({ value: c.id, label: c.name }))]} />
        <form onSubmit={(e) => { e.preventDefault(); setPage(1); setSearchQuery(searchInput.trim()); }} className="flex gap-2">
          <Input label="Search" placeholder="Course name or code..." value={searchInput} onChange={(e) => setSearchInput(e.target.value)} leftIcon={<Search className="w-4 h-4" />} />
          <Button type="submit" variant="outline" className="mt-6">Go</Button>
        </form>
        <label className="flex items-center gap-2 text-xs pb-2"><input type="checkbox" checked={includeInactive} onChange={(e) => { setIncludeInactive(e.target.checked); setPage(1); }} />Show Inactive</label>
      </div>

      {loadError ? <ErrorState title="Unable to load courses" message={loadError} onRetry={() => void loadCourses()} /> : isLoading ? (
        <Card><div role="status" className="py-10 flex justify-center gap-2 text-slate-500"><Loader2 className="w-5 h-5 animate-spin text-blue-600" /><span>Loading...</span></div></Card>
      ) : courses.length === 0 ? (
        <EmptyState title="No courses found" description="Create courses like Class 10 Tuition, NEET Foundation, or TNPSC Group 2." actionLabel="Add Course" onAction={() => openModal()} />
      ) : (
        <div className="space-y-3">
          {courses.map((c) => (
            <Card key={c.id}>
              <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
                <div>
                  <div className="flex items-center gap-2 flex-wrap">
                    <span className="font-mono text-xs font-bold text-blue-600">{c.courseCode}</span>
                    <h2 className="text-sm font-semibold">{c.courseName}</h2>
                    <Badge variant="brand" size="sm">{c.categoryName}</Badge>
                    <Badge variant="neutral" size="sm">{c.levelName}</Badge>
                    <Badge variant={c.status ? 'success' : 'danger'} size="sm">{c.status ? 'Active' : 'Inactive'}</Badge>
                  </div>
                  <p className="text-xs text-slate-500 mt-1">
                    Default Monthly Fee: {c.defaultMonthlyFee.toFixed(2)} • Subjects: {c.subjects.map((s) => s.subjectName).join(', ') || 'None'}
                  </p>
                </div>
                <div className="flex gap-1.5">
                  <Button size="sm" variant="outline" leftIcon={<Edit2 className="w-3.5 h-3.5" />} onClick={() => openModal(c)}>Edit</Button>
                  {c.status ? (
                    <Button size="sm" variant="ghost" leftIcon={<Trash2 className="w-3.5 h-3.5 text-rose-500" />} onClick={() => void handleDeactivate(c)}>Deactivate</Button>
                  ) : (
                    <Button size="sm" variant="outline" leftIcon={<RotateCcw className="w-3.5 h-3.5 text-emerald-600" />} onClick={() => void handleRestore(c)}>Restore</Button>
                  )}
                </div>
              </div>
            </Card>
          ))}
          <Pagination currentPage={page} totalPages={Math.max(1, Math.ceil(totalCount / pageSize))} totalItems={totalCount} pageSize={pageSize} onPageChange={setPage} />
        </div>
      )}

      <Modal isOpen={modalOpen} onClose={() => !isSaving && setModalOpen(false)} title={editing ? 'Edit Course' : 'Add Course'} size="lg">
        <form onSubmit={handleSave} className="space-y-4" noValidate>
          {formError && <div role="alert" className="p-3 rounded-xl bg-rose-50 border border-rose-200 flex gap-2 text-xs text-rose-700"><AlertCircle className="w-4 h-4 shrink-0" /><span>{formError}</span></div>}
          <div className="grid grid-cols-2 gap-3">
            <Input label="Course Code" value={courseCode} onChange={(e) => setCourseCode(e.target.value)} required />
            <Input label="Course Name" value={courseName} onChange={(e) => setCourseName(e.target.value)} required />
          </div>
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <Select label="Category" value={categoryId} onChange={(e) => setCategoryId(e.target.value)} options={categories.map((c) => ({ value: c.id, label: c.name }))} required />
            <Select label="Level" value={levelId} onChange={(e) => setLevelId(e.target.value)} options={levels.map((l) => ({ value: l.id, label: l.name }))} required />
            <Select label="Class / Grade" value={classId} onChange={(e) => setClassId(e.target.value)} options={[{ value: '', label: 'Optional' }, ...classes.map((c) => ({ value: c.id, label: c.name }))]} />
          </div>
          <Input label="Default Monthly Fee" type="number" step="0.01" value={defaultFee} onChange={(e) => setDefaultFee(e.target.value)} />
          <div>
            <p className="text-xs font-semibold text-slate-600 mb-2">Subjects</p>
            <div className="flex flex-wrap gap-2">
              {subjects.map((s) => (
                <label key={s.id} className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-lg border border-slate-200 text-xs cursor-pointer">
                  <input type="checkbox" checked={selectedSubjectIds.includes(s.id)} onChange={() => toggleSubject(s.id)} />
                  {s.name}
                </label>
              ))}
            </div>
          </div>
          <div className="pt-2 flex justify-end gap-2">
            <Button type="button" variant="outline" onClick={() => setModalOpen(false)}>Cancel</Button>
            <Button type="submit" variant="primary" isLoading={isSaving}>Save Course</Button>
          </div>
        </form>
      </Modal>
    </div>
  );
};

export default TuitionCoursesPage;
