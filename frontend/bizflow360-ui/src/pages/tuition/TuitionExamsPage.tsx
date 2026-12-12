import React, { useCallback, useEffect, useState } from 'react';
import { Award, Plus, Trash2, RotateCcw, Loader2, AlertCircle, Save } from 'lucide-react';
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
import type {
  TuitionBatchDto,
  TuitionCourseDto,
  TuitionEnrollmentDto,
  TuitionExamDto,
  TuitionExamPerformanceReportDto,
  TuitionMasterDto,
} from '../../api/types/tuition';

export const TuitionExamsPage: React.FC = () => {
  const { success, error: toastError } = useToast();

  const [exams, setExams] = useState<TuitionExamDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const pageSize = 10;
  const [includeInactive, setIncludeInactive] = useState(false);

  const [examTypes, setExamTypes] = useState<TuitionMasterDto[]>([]);
  const [courses, setCourses] = useState<TuitionCourseDto[]>([]);
  const [batches, setBatches] = useState<TuitionBatchDto[]>([]);
  const [subjects, setSubjects] = useState<TuitionMasterDto[]>([]);

  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  // Create Exam Modal
  const [modalOpen, setModalOpen] = useState(false);
  const [examName, setExamName] = useState('');
  const [examTypeId, setExamTypeId] = useState('');
  const [courseId, setCourseId] = useState('');
  const [batchId, setBatchId] = useState('');
  const [subjectId, setSubjectId] = useState('');
  const [examDate, setExamDate] = useState(new Date().toISOString().slice(0, 10));
  const [maxMarks, setMaxMarks] = useState('100');
  const [passMarks, setPassMarks] = useState('35');
  const [formError, setFormError] = useState<string | null>(null);
  const [isSavingExam, setIsSavingExam] = useState(false);

  // Results & Marks Panel
  const [selectedExam, setSelectedExam] = useState<TuitionExamDto | null>(null);
  const [perfReport, setPerfReport] = useState<TuitionExamPerformanceReportDto | null>(null);
  const [batchEnrollments, setBatchEnrollments] = useState<TuitionEnrollmentDto[]>([]);
  const [draftMarks, setDraftMarks] = useState<Record<string, { marks: string; remarks: string }>>({});
  const [isSavingMarks, setIsSavingMarks] = useState(false);

  useEffect(() => {
    const controller = new AbortController();
    Promise.all([
      tuitionService.getMasters('exam-types', { includeInactive: false }, controller.signal),
      tuitionService.getCourses({ includeInactive: false, page: 1, pageSize: 100 }, controller.signal),
      tuitionService.getBatches({ includeInactive: false, page: 1, pageSize: 100 }, controller.signal),
      tuitionService.getMasters('subjects', { includeInactive: false }, controller.signal),
    ]).then(([et, c, b, s]) => {
      if (et.success && et.data) setExamTypes(et.data);
      if (c.success && c.data) setCourses(c.data.items);
      if (b.success && b.data) setBatches(b.data.items);
      if (s.success && s.data) setSubjects(s.data);
    }).catch(() => {});
    return () => controller.abort();
  }, []);

  const loadExams = useCallback(async (signal?: AbortSignal) => {
    setIsLoading(true);
    setLoadError(null);
    try {
      const res = await tuitionService.getExams({ includeInactive, page, pageSize }, signal);
      if (!res.success || !res.data) throw new Error(res.message || 'Failed to load exams.');
      setExams(res.data.items);
      setTotalCount(res.data.totalCount);
    } catch (err: unknown) {
      if ((err as { isCanceled?: boolean })?.isCanceled) return;
      setLoadError(err instanceof Error ? err.message : 'Unable to load exams.');
    } finally {
      setIsLoading(false);
    }
  }, [includeInactive, page]);

  useEffect(() => {
    const controller = new AbortController();
    void loadExams(controller.signal);
    return () => controller.abort();
  }, [loadExams]);

  const openResultsPanel = async (exam: TuitionExamDto) => {
    setSelectedExam(exam);
    try {
      const [repRes, enrRes] = await Promise.all([
        tuitionService.getExamResults(exam.id),
        tuitionService.getEnrollments({ batchId: exam.batchId, page: 1, pageSize: 100 }),
      ]);
      if (repRes.success && repRes.data) {
        setPerfReport(repRes.data);
        const map: Record<string, { marks: string; remarks: string }> = {};
        for (const r of repRes.data.rankedResults) {
          map[r.studentId] = { marks: String(r.marksObtained), remarks: r.remarks ?? '' };
        }
        setDraftMarks(map);
      }
      if (enrRes.success && enrRes.data) setBatchEnrollments(enrRes.data.items);
    } catch (err: unknown) {
      toastError('Load failed', err instanceof Error ? err.message : 'Unable to load exam results.');
    }
  };

  const handleSaveMarks = async () => {
    if (!selectedExam || isSavingMarks) return;
    const entries = batchEnrollments
      .filter((en) => draftMarks[en.studentId]?.marks !== undefined && draftMarks[en.studentId].marks !== '')
      .map((en) => ({
        studentId: en.studentId,
        enrollmentId: en.id,
        marksObtained: Number(draftMarks[en.studentId].marks),
        remarks: draftMarks[en.studentId].remarks?.trim() || null,
      }));
    if (entries.length === 0) return;

    setIsSavingMarks(true);
    try {
      const res = await tuitionService.recordExamResults(selectedExam.id, entries);
      if (!res.success || !res.data) throw new Error(res.message || 'Save failed.');
      setPerfReport(res.data);
      success('Results saved', 'Marks, grades, and ranks updated.');
      await loadExams();
    } catch (err: unknown) {
      toastError('Save failed', err instanceof Error ? err.message : 'Unable to save exam results.');
    } finally {
      setIsSavingMarks(false);
    }
  };

  const handleCreateExam = async (e: React.FormEvent) => {
    e.preventDefault();
    if (isSavingExam) return;
    setFormError(null);
    if (!examName.trim() || !examTypeId || !courseId || !batchId) {
      setFormError('Exam name, type, course, and batch are required.');
      return;
    }
    setIsSavingExam(true);
    try {
      const res = await tuitionService.createExam({
        examName: examName.trim(),
        examTypeId,
        courseId,
        batchId,
        subjectId: subjectId || null,
        examDate,
        maxMarks: Number(maxMarks) || 100,
        passMarks: Number(passMarks) || 35,
      });
      if (!res.success) throw new Error(res.message || 'Create failed.');
      success('Exam scheduled', examName.trim());
      setModalOpen(false);
      await loadExams();
    } catch (err: unknown) {
      setFormError(err instanceof Error ? err.message : 'Unable to create exam.');
    } finally {
      setIsSavingExam(false);
    }
  };

  const handleDeactivate = async (ex: TuitionExamDto) => {
    if (!window.confirm(`Deactivate exam "${ex.examName}"?`)) return;
    try {
      const res = await tuitionService.softDeleteExam(ex.id);
      if (!res.success) throw new Error(res.message || 'Failed.');
      success('Exam deactivated', ex.examName);
      await loadExams();
    } catch (err: unknown) {
      toastError('Failed', err instanceof Error ? err.message : 'Unable to deactivate.');
    }
  };

  const handleRestore = async (ex: TuitionExamDto) => {
    try {
      const res = await tuitionService.restoreExam(ex.id);
      if (!res.success) throw new Error(res.message || 'Failed.');
      success('Exam restored', ex.examName);
      await loadExams();
    } catch (err: unknown) {
      toastError('Failed', err instanceof Error ? err.message : 'Unable to restore.');
    }
  };

  const courseBatches = batches.filter((b) => b.courseId === courseId);

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
            <Award className="w-6 h-6 text-blue-600" />
            Exams &amp; Results
          </h1>
          <p className="text-sm text-slate-500 mt-1">Schedule batch/subject exams, enter marks, and compute grades and ranks.</p>
        </div>
        <Button
          variant="primary"
          leftIcon={<Plus className="w-4 h-4" />}
          onClick={() => {
            setExamName('');
            setExamTypeId(examTypes[0]?.id ?? '');
            setCourseId(courses[0]?.id ?? '');
            setBatchId('');
            setSubjectId('');
            setFormError(null);
            setModalOpen(true);
          }}
        >
          Schedule Exam
        </Button>
      </div>

      <label className="inline-flex items-center gap-2 text-xs">
        <input type="checkbox" checked={includeInactive} onChange={(e) => { setIncludeInactive(e.target.checked); setPage(1); }} />
        Show Inactive Exams
      </label>

      {loadError ? <ErrorState title="Unable to load exams" message={loadError} onRetry={() => void loadExams()} /> : isLoading ? (
        <Card><div role="status" className="py-10 flex justify-center gap-2 text-slate-500"><Loader2 className="w-5 h-5 animate-spin text-blue-600" /><span>Loading exams...</span></div></Card>
      ) : exams.length === 0 ? (
        <EmptyState title="No exams scheduled" description="Create an exam to record student marks and calculate ranks." actionLabel="Schedule Exam" onAction={() => setModalOpen(true)} />
      ) : (
        <div className="space-y-3">
          {exams.map((ex) => (
            <Card key={ex.id}>
              <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
                <div>
                  <div className="flex items-center gap-2 flex-wrap">
                    <span className="font-mono text-xs font-bold text-blue-600">{ex.examDate}</span>
                    <h2 className="text-sm font-semibold">{ex.examName}</h2>
                    <Badge variant="brand" size="sm">{ex.examTypeName}</Badge>
                    <Badge variant={ex.status ? 'success' : 'danger'} size="sm">{ex.status ? 'Active' : 'Inactive'}</Badge>
                  </div>
                  <p className="text-xs text-slate-500 mt-1">
                    {ex.courseName} • {ex.batchName}{ex.subjectName ? ` • ${ex.subjectName}` : ''} • Max: {ex.maxMarks} (Pass: {ex.passMarks}) • Results: {ex.resultCount}
                  </p>
                </div>
                <div className="flex gap-1.5">
                  <Button size="sm" variant="primary" onClick={() => void openResultsPanel(ex)}>Marks &amp; Ranks</Button>
                  {ex.status ? (
                    <Button size="sm" variant="ghost" leftIcon={<Trash2 className="w-3.5 h-3.5 text-rose-500" />} onClick={() => void handleDeactivate(ex)}>Deactivate</Button>
                  ) : (
                    <Button size="sm" variant="outline" leftIcon={<RotateCcw className="w-3.5 h-3.5 text-emerald-600" />} onClick={() => void handleRestore(ex)}>Restore</Button>
                  )}
                </div>
              </div>
            </Card>
          ))}
          <Pagination currentPage={page} totalPages={Math.max(1, Math.ceil(totalCount / pageSize))} totalItems={totalCount} pageSize={pageSize} onPageChange={setPage} />
        </div>
      )}

      {selectedExam && (
        <div className="space-y-4">
          <Card
            title={`Enter Marks — ${selectedExam.examName} (Max: ${selectedExam.maxMarks})`}
            action={
              <Button size="sm" variant="primary" leftIcon={<Save className="w-3.5 h-3.5" />} isLoading={isSavingMarks} onClick={() => void handleSaveMarks()}>
                Save Marks
              </Button>
            }
          >
            {batchEnrollments.length === 0 ? (
              <p className="text-xs text-slate-500">No enrolled students found in this batch.</p>
            ) : (
              <div className="space-y-2">
                {batchEnrollments.map((en) => {
                  const row = draftMarks[en.studentId] ?? { marks: '', remarks: '' };
                  return (
                    <div key={en.id} className="grid grid-cols-1 sm:grid-cols-12 gap-2 items-center p-2 rounded-lg border border-slate-200 dark:border-slate-800 text-xs">
                      <div className="sm:col-span-5"><strong>{en.studentName}</strong> ({en.admissionNumber})</div>
                      <div className="sm:col-span-3">
                        <Input
                          aria-label={`Marks for ${en.studentName}`}
                          type="number"
                          step="0.01"
                          placeholder={`0 - ${selectedExam.maxMarks}`}
                          value={row.marks}
                          onChange={(e) => setDraftMarks((prev) => ({ ...prev, [en.studentId]: { ...row, marks: e.target.value } }))}
                        />
                      </div>
                      <div className="sm:col-span-4">
                        <Input
                          placeholder="Remarks"
                          value={row.remarks}
                          onChange={(e) => setDraftMarks((prev) => ({ ...prev, [en.studentId]: { ...row, remarks: e.target.value } }))}
                        />
                      </div>
                    </div>
                  );
                })}
              </div>
            )}
          </Card>

          {perfReport && perfReport.rankedResults.length > 0 && (
            <Card
              title="Exam Performance & Ranks"
              description={`Pass Rate: ${perfReport.passPercentage}% • Average: ${perfReport.averageMarks} • Highest: ${perfReport.highestMarks}`}
            >
              <div className="space-y-2 text-xs">
                {perfReport.rankedResults.map((r) => (
                  <div key={r.id} className="p-2.5 rounded-lg bg-slate-50 dark:bg-slate-800/50 flex justify-between items-center">
                    <span><strong>Rank #{r.rank}</strong> — {r.studentName} ({r.admissionNumber})</span>
                    <span className="flex items-center gap-2">
                      <span>{r.marksObtained}/{r.maxMarks} ({r.percentage}%)</span>
                      {r.gradeName && <Badge variant="brand" size="sm">{r.gradeName}</Badge>}
                      <Badge variant={r.isPassed ? 'success' : 'danger'} size="sm">{r.isPassed ? 'Pass' : 'Fail'}</Badge>
                    </span>
                  </div>
                ))}
              </div>
            </Card>
          )}
        </div>
      )}

      <Modal isOpen={modalOpen} onClose={() => !isSavingExam && setModalOpen(false)} title="Schedule Exam">
        <form onSubmit={handleCreateExam} className="space-y-4" noValidate>
          {formError && <div role="alert" className="p-3 rounded-xl bg-rose-50 border border-rose-200 flex gap-2 text-xs text-rose-700"><AlertCircle className="w-4 h-4 shrink-0" /><span>{formError}</span></div>}
          <Input label="Exam Name" value={examName} onChange={(e) => setExamName(e.target.value)} required />
          <div className="grid grid-cols-2 gap-3">
            <Select label="Exam Type" value={examTypeId} onChange={(e) => setExamTypeId(e.target.value)} options={examTypes.map((et) => ({ value: et.id, label: et.name }))} required />
            <Input label="Exam Date" type="date" value={examDate} onChange={(e) => setExamDate(e.target.value)} required />
          </div>
          <div className="grid grid-cols-2 gap-3">
            <Select label="Course" value={courseId} onChange={(e) => { setCourseId(e.target.value); setBatchId(''); }} options={courses.map((c) => ({ value: c.id, label: c.courseName }))} required />
            <Select label="Batch" value={batchId} onChange={(e) => setBatchId(e.target.value)} options={[{ value: '', label: 'Select batch...' }, ...courseBatches.map((b) => ({ value: b.id, label: b.batchName }))]} required />
          </div>
          <Select label="Subject (Optional)" value={subjectId} onChange={(e) => setSubjectId(e.target.value)} options={[{ value: '', label: 'All / Combined' }, ...subjects.map((s) => ({ value: s.id, label: s.name }))]} />
          <div className="grid grid-cols-2 gap-3">
            <Input label="Max Marks" type="number" value={maxMarks} onChange={(e) => setMaxMarks(e.target.value)} required />
            <Input label="Pass Marks" type="number" value={passMarks} onChange={(e) => setPassMarks(e.target.value)} required />
          </div>
          <div className="pt-2 flex justify-end gap-2">
            <Button type="button" variant="outline" onClick={() => setModalOpen(false)}>Cancel</Button>
            <Button type="submit" variant="primary" isLoading={isSavingExam}>Schedule</Button>
          </div>
        </form>
      </Modal>
    </div>
  );
};

export default TuitionExamsPage;
