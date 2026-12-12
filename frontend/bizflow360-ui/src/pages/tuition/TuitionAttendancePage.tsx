import React, { useCallback, useEffect, useState } from 'react';
import { CalendarCheck, Plus, CheckCircle2, XCircle, Loader2, AlertCircle, Save, BellRing, Share2 } from 'lucide-react';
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
import {
  TuitionSessionStatus,
  type TuitionAbsentAlertDto,
  type TuitionAttendanceRecordDto,
  type TuitionBatchAttendanceReportDto,
  type TuitionBatchDto,
  type TuitionBatchSessionDto,
  type TuitionLowAttendanceStudentDto,
  type TuitionMasterDto,
  type TuitionTeacherDto,
} from '../../api/types/tuition';

const SESSION_STATUS_META: Record<TuitionSessionStatus, { label: string; variant: 'brand' | 'success' | 'danger' }> = {
  [TuitionSessionStatus.Scheduled]: { label: 'Scheduled', variant: 'brand' },
  [TuitionSessionStatus.Completed]: { label: 'Completed', variant: 'success' },
  [TuitionSessionStatus.Cancelled]: { label: 'Cancelled', variant: 'danger' },
};

export const TuitionAttendancePage: React.FC = () => {
  const { success, error: toastError } = useToast();

  const [sessions, setSessions] = useState<TuitionBatchSessionDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const pageSize = 10;
  const [filterBatchId, setFilterBatchId] = useState('');

  const [batches, setBatches] = useState<TuitionBatchDto[]>([]);
  const [subjects, setSubjects] = useState<TuitionMasterDto[]>([]);
  const [teachers, setTeachers] = useState<TuitionTeacherDto[]>([]);
  const [attendanceStatuses, setAttendanceStatuses] = useState<TuitionMasterDto[]>([]);

  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  // Schedule Session Modal
  const [createOpen, setCreateOpen] = useState(false);
  const [batchId, setBatchId] = useState('');
  const [subjectId, setSubjectId] = useState('');
  const [teacherId, setTeacherId] = useState('');
  const [sessionDate, setSessionDate] = useState(new Date().toISOString().slice(0, 10));
  const [startTime, setStartTime] = useState('09:00');
  const [endTime, setEndTime] = useState('10:30');
  const [topic, setTopic] = useState('');
  const [formError, setFormError] = useState<string | null>(null);
  const [isSavingSession, setIsSavingSession] = useState(false);

  // Mark Attendance Drawer/Panel
  const [selectedSession, setSelectedSession] = useState<TuitionBatchSessionDto | null>(null);
  const [attendanceRows, setAttendanceRows] = useState<TuitionAttendanceRecordDto[]>([]);
  const [draftMarks, setDraftMarks] = useState<Record<string, { statusId: string; remarks: string }>>({});
  const [isLoadingAttendance, setIsLoadingAttendance] = useState(false);
  const [isSavingAttendance, setIsSavingAttendance] = useState(false);
  const [absentAlertsOpen, setAbsentAlertsOpen] = useState(false);
  const [absentAlerts, setAbsentAlerts] = useState<TuitionAbsentAlertDto[]>([]);

  // Daily & Low Attendance Report
  const [reportDate, setReportDate] = useState(new Date().toISOString().slice(0, 10));
  const [dailyReport, setDailyReport] = useState<TuitionBatchAttendanceReportDto[]>([]);
  const [lowAttendance, setLowAttendance] = useState<TuitionLowAttendanceStudentDto[]>([]);

  useEffect(() => {
    const controller = new AbortController();
    Promise.all([
      tuitionService.getBatches({ includeInactive: false, page: 1, pageSize: 100 }, controller.signal),
      tuitionService.getMasters('subjects', { includeInactive: false }, controller.signal),
      tuitionService.getTeachers({ includeInactive: false, page: 1, pageSize: 100 }, controller.signal),
      tuitionService.getMasters('attendance-statuses', { includeInactive: false }, controller.signal),
    ]).then(([b, s, t, st]) => {
      if (b.success && b.data) setBatches(b.data.items);
      if (s.success && s.data) setSubjects(s.data);
      if (t.success && t.data) setTeachers(t.data.items);
      if (st.success && st.data) setAttendanceStatuses(st.data);
    }).catch(() => {});
    return () => controller.abort();
  }, []);

  const loadSessions = useCallback(async (signal?: AbortSignal) => {
    setIsLoading(true);
    setLoadError(null);
    try {
      const res = await tuitionService.getSessions({ batchId: filterBatchId || undefined, page, pageSize }, signal);
      if (!res.success || !res.data) throw new Error(res.message || 'Failed to load sessions.');
      setSessions(res.data.items);
      setTotalCount(res.data.totalCount);
    } catch (err: unknown) {
      if ((err as { isCanceled?: boolean })?.isCanceled) return;
      setLoadError(err instanceof Error ? err.message : 'Unable to load sessions.');
    } finally {
      setIsLoading(false);
    }
  }, [filterBatchId, page]);

  const loadReports = useCallback(async (signal?: AbortSignal) => {
    try {
      const from = `${reportDate.slice(0, 7)}-01`;
      const [dailyRes, lowRes] = await Promise.all([
        tuitionService.getDailyAttendanceReport(reportDate, filterBatchId || undefined, signal),
        tuitionService.getLowAttendanceReport(from, reportDate, filterBatchId || undefined, 75, signal),
      ]);
      if (dailyRes.success && dailyRes.data) setDailyReport(dailyRes.data);
      if (lowRes.success && lowRes.data) setLowAttendance(lowRes.data);
    } catch {
      // Non-blocking report refresh
    }
  }, [reportDate, filterBatchId]);

  useEffect(() => {
    const controller = new AbortController();
    void loadSessions(controller.signal);
    void loadReports(controller.signal);
    return () => controller.abort();
  }, [loadSessions, loadReports]);

  const openSessionAttendance = async (session: TuitionBatchSessionDto) => {
    setSelectedSession(session);
    setIsLoadingAttendance(true);
    try {
      const res = await tuitionService.getSessionAttendance(session.id);
      if (!res.success || !res.data) throw new Error(res.message || 'Unable to load attendance sheet.');
      setAttendanceRows(res.data);
      const defaultStatusId = attendanceStatuses[0]?.id ?? '';
      const nextDraft: Record<string, { statusId: string; remarks: string }> = {};
      for (const row of res.data) {
        nextDraft[row.enrollmentId] = {
          statusId: row.attendanceStatusId ?? defaultStatusId,
          remarks: row.remarks ?? '',
        };
      }
      setDraftMarks(nextDraft);
    } catch (err: unknown) {
      toastError('Load failed', err instanceof Error ? err.message : 'Unable to load session attendance.');
    } finally {
      setIsLoadingAttendance(false);
    }
  };

  const handleSaveAttendance = async () => {
    if (!selectedSession || isSavingAttendance) return;
    const entries = Object.entries(draftMarks)
      .filter(([, v]) => Boolean(v.statusId))
      .map(([enrollmentId, v]) => ({
        enrollmentId,
        attendanceStatusId: v.statusId,
        remarks: v.remarks.trim() || null,
      }));
    if (entries.length === 0) return;

    setIsSavingAttendance(true);
    try {
      const res = await tuitionService.recordSessionAttendance(selectedSession.id, entries);
      if (!res.success || !res.data) throw new Error(res.message || 'Save failed.');
      setAttendanceRows(res.data);
      success('Attendance saved', `Recorded attendance for ${entries.length} students.`);
      await Promise.all([loadSessions(), loadReports()]);
    } catch (err: unknown) {
      toastError('Save failed', err instanceof Error ? err.message : 'Unable to save attendance.');
    } finally {
      setIsSavingAttendance(false);
    }
  };

  const handleCreateSession = async (e: React.FormEvent) => {
    e.preventDefault();
    if (isSavingSession) return;
    setFormError(null);
    if (!batchId || !sessionDate || !startTime || !endTime) {
      setFormError('Batch, date, start time, and end time are required.');
      return;
    }
    if (endTime <= startTime) {
      setFormError('End time must be after start time.');
      return;
    }
    setIsSavingSession(true);
    try {
      const res = await tuitionService.createSession({
        batchId,
        subjectId: subjectId || null,
        teacherId: teacherId || null,
        sessionDate,
        startTime: `${startTime}:00`,
        endTime: `${endTime}:00`,
        topic: topic.trim() || null,
      });
      if (!res.success || !res.data) throw new Error(res.message || 'Create failed.');
      success('Session scheduled', `Session created for ${res.data.sessionDate}.`);
      setCreateOpen(false);
      await loadSessions();
    } catch (err: unknown) {
      setFormError(err instanceof Error ? err.message : 'Unable to schedule session.');
    } finally {
      setIsSavingSession(false);
    }
  };

  const handleSessionStatus = async (s: TuitionBatchSessionDto, status: TuitionSessionStatus) => {
    if (status === TuitionSessionStatus.Cancelled && !window.confirm('Cancel this session?')) return;
    try {
      const res = await tuitionService.changeSessionStatus(s.id, { status });
      if (!res.success) throw new Error(res.message || 'Status update failed.');
      success('Session updated', `Marked ${SESSION_STATUS_META[status].label}.`);
      if (selectedSession?.id === s.id && res.data) setSelectedSession(res.data);
      await Promise.all([loadSessions(), loadReports()]);
    } catch (err: unknown) {
      toastError('Error', err instanceof Error ? err.message : 'Unable to update session status.');
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
            <CalendarCheck className="w-6 h-6 text-blue-600" />
            Batch Sessions &amp; Attendance
          </h1>
          <p className="text-sm text-slate-500 mt-1">Schedule batch classes, record attendance with audit history, and monitor attendance %.</p>
        </div>
        <Button variant="primary" leftIcon={<Plus className="w-4 h-4" />} onClick={() => { setBatchId(batches[0]?.id ?? ''); setSubjectId(''); setTeacherId(''); setTopic(''); setFormError(null); setCreateOpen(true); }}>
          Schedule Session
        </Button>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 max-w-xl">
        <Select
          label="Filter by Batch"
          value={filterBatchId}
          onChange={(e) => { setFilterBatchId(e.target.value); setPage(1); }}
          options={[{ value: '', label: 'All Batches' }, ...batches.map((b) => ({ value: b.id, label: b.batchName }))]}
        />
        <Input label="Report Date" type="date" value={reportDate} onChange={(e) => setReportDate(e.target.value)} />
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        <div className="lg:col-span-2 space-y-3">
          {loadError ? (
            <ErrorState title="Unable to load sessions" message={loadError} onRetry={() => void loadSessions()} />
          ) : isLoading ? (
            <Card><div role="status" className="py-10 flex justify-center gap-2 text-slate-500"><Loader2 className="w-5 h-5 animate-spin text-blue-600" /><span>Loading sessions...</span></div></Card>
          ) : sessions.length === 0 ? (
            <EmptyState title="No sessions scheduled" description="Schedule a batch session to mark student attendance." actionLabel="Schedule Session" onAction={() => setCreateOpen(true)} />
          ) : (
            <>
              {sessions.map((s) => {
                const meta = SESSION_STATUS_META[s.sessionStatus];
                return (
                  <Card key={s.id} className={selectedSession?.id === s.id ? 'border-blue-600 ring-1 ring-blue-600/20' : undefined}>
                    <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
                      <div>
                        <div className="flex items-center gap-2 flex-wrap">
                          <span className="font-mono text-xs font-bold text-blue-600">{s.sessionDate}</span>
                          <span className="text-xs text-slate-500">{s.startTime.slice(0, 5)}–{s.endTime.slice(0, 5)}</span>
                          <h2 className="text-sm font-semibold">{s.batchName}</h2>
                          <Badge variant={meta.variant} size="sm">{meta.label}</Badge>
                        </div>
                        <p className="text-xs text-slate-500 mt-1">
                          {s.subjectName ? `${s.subjectName} • ` : ''}{s.topic || 'Regular Session'} • Marked: {s.recordedCount}
                        </p>
                      </div>
                      <div className="flex flex-wrap gap-1.5">
                        <Button size="sm" variant="primary" onClick={() => void openSessionAttendance(s)}>Attendance</Button>
                        {s.sessionStatus === TuitionSessionStatus.Scheduled && (
                          <>
                            <Button size="sm" variant="outline" leftIcon={<CheckCircle2 className="w-3.5 h-3.5 text-emerald-600" />} onClick={() => void handleSessionStatus(s, TuitionSessionStatus.Completed)}>Complete</Button>
                            <Button size="sm" variant="ghost" leftIcon={<XCircle className="w-3.5 h-3.5 text-rose-500" />} onClick={() => void handleSessionStatus(s, TuitionSessionStatus.Cancelled)}>Cancel</Button>
                          </>
                        )}
                      </div>
                    </div>
                  </Card>
                );
              })}
              <Pagination currentPage={page} totalPages={Math.max(1, Math.ceil(totalCount / pageSize))} totalItems={totalCount} pageSize={pageSize} onPageChange={setPage} />
            </>
          )}
        </div>

        <div className="space-y-4">
          <Card title="Daily Attendance Summary" description={reportDate}>
            {dailyReport.length === 0 ? (
              <p className="text-xs text-slate-500">No attendance recorded for {reportDate}.</p>
            ) : (
              <div className="space-y-2 text-xs">
                {dailyReport.map((r) => (
                  <div key={r.batchId} className="p-2.5 rounded-lg bg-slate-50 dark:bg-slate-800/50 flex justify-between">
                    <span className="font-semibold">{r.batchName}</span>
                    <span>{r.presentMarks}/{r.totalMarks} ({r.attendancePercentage}%)</span>
                  </div>
                ))}
              </div>
            )}
          </Card>

          <Card title="Low Attendance (< 75%)" description="Month-to-date alerts">
            {lowAttendance.length === 0 ? (
              <p className="text-xs text-slate-500">All tracked students are at or above 75%.</p>
            ) : (
              <div className="space-y-2 text-xs">
                {lowAttendance.map((st) => (
                  <div key={st.studentId} className="p-2.5 rounded-lg bg-rose-50 dark:bg-rose-950/30 flex justify-between text-rose-700 dark:text-rose-300">
                    <span>{st.studentName} ({st.admissionNumber})</span>
                    <strong>{st.attendancePercentage}%</strong>
                  </div>
                ))}
              </div>
            )}
          </Card>
        </div>
      </div>

      {selectedSession && (
        <Card
          title={`Mark Attendance — ${selectedSession.batchName} (${selectedSession.sessionDate})`}
          action={
            <div className="flex gap-2">
              <Button
                size="sm"
                variant="outline"
                leftIcon={<BellRing className="w-3.5 h-3.5" />}
                onClick={async () => {
                  const res = await tuitionService.getAbsentAlerts(selectedSession.id);
                  setAbsentAlerts(res.data ?? []);
                  setAbsentAlertsOpen(true);
                }}
              >
                Absent Alerts
              </Button>
              {selectedSession.sessionStatus !== TuitionSessionStatus.Cancelled && (
                <Button size="sm" variant="primary" leftIcon={<Save className="w-3.5 h-3.5" />} isLoading={isSavingAttendance} onClick={() => void handleSaveAttendance()}>
                  Save Attendance
                </Button>
              )}
            </div>
          }
        >
          {isLoadingAttendance ? (
            <div role="status" className="py-6 flex justify-center gap-2 text-slate-500"><Loader2 className="w-4 h-4 animate-spin" /><span>Loading students...</span></div>
          ) : attendanceRows.length === 0 ? (
            <p className="text-xs text-slate-500">No active enrollments in this batch yet.</p>
          ) : (
            <div className="space-y-2.5">
              {attendanceRows.map((row) => {
                const draft = draftMarks[row.enrollmentId] ?? { statusId: attendanceStatuses[0]?.id ?? '', remarks: '' };
                return (
                  <div key={row.enrollmentId} className="grid grid-cols-1 sm:grid-cols-12 gap-2 items-center p-2.5 rounded-lg border border-slate-200 dark:border-slate-800 text-xs">
                    <div className="sm:col-span-4">
                      <p className="font-semibold">{row.studentName}</p>
                      <p className="text-slate-400 font-mono">{row.admissionNumber}</p>
                    </div>
                    <div className="sm:col-span-3">
                      <Select
                        aria-label={`Status for ${row.studentName}`}
                        value={draft.statusId}
                        disabled={selectedSession.sessionStatus === TuitionSessionStatus.Cancelled}
                        onChange={(e) => setDraftMarks((prev) => ({ ...prev, [row.enrollmentId]: { ...draft, statusId: e.target.value } }))}
                        options={attendanceStatuses.map((st) => ({ value: st.id, label: st.name }))}
                      />
                    </div>
                    <div className="sm:col-span-5">
                      <Input
                        placeholder="Optional remarks"
                        value={draft.remarks}
                        disabled={selectedSession.sessionStatus === TuitionSessionStatus.Cancelled}
                        onChange={(e) => setDraftMarks((prev) => ({ ...prev, [row.enrollmentId]: { ...draft, remarks: e.target.value } }))}
                      />
                    </div>
                  </div>
                );
              })}
            </div>
          )}
        </Card>
      )}

      <Modal isOpen={absentAlertsOpen} onClose={() => setAbsentAlertsOpen(false)} title="Parent Absent Alerts">
        {absentAlerts.length === 0 ? (
          <p className="text-sm text-slate-500 py-4">No absent students recorded for this session.</p>
        ) : (
          <div className="space-y-3">
            {absentAlerts.map((alert) => (
              <div key={alert.studentId} className="p-3 rounded-xl border border-slate-200 dark:border-slate-800 space-y-2 text-xs">
                <div className="flex items-center justify-between">
                  <span className="font-semibold text-sm">{alert.studentName} ({alert.admissionNumber})</span>
                  <span className="text-slate-500">{alert.recipientName} • {alert.recipientPhone}</span>
                </div>
                <p className="text-slate-600 dark:text-slate-300">{alert.preparedMessage}</p>
                <div className="flex justify-end">
                  <Button
                    size="sm"
                    variant="outline"
                    leftIcon={<Share2 className="w-3.5 h-3.5" />}
                    onClick={async () => {
                      await tuitionService.logCommunication({
                        studentId: alert.studentId,
                        batchId: selectedSession?.batchId ?? null,
                        recipientName: alert.recipientName,
                        recipientPhone: alert.recipientPhone,
                        channel: 'WhatsAppManual',
                        category: 'AbsentAlert',
                        messagePreview: alert.preparedMessage,
                        referenceId: selectedSession?.id ?? null,
                      }).catch(() => {});
                      const phone = alert.recipientPhone.replace(/\D/g, '');
                      window.open(`https://wa.me/${phone}?text=${encodeURIComponent(alert.preparedMessage)}`, '_blank', 'noopener,noreferrer');
                    }}
                  >
                    Open WhatsApp
                  </Button>
                </div>
              </div>
            ))}
          </div>
        )}
      </Modal>

      <Modal isOpen={createOpen} onClose={() => !isSavingSession && setCreateOpen(false)} title="Schedule Batch Session">
        <form onSubmit={handleCreateSession} className="space-y-4" noValidate>
          {formError && <div role="alert" className="p-3 rounded-xl bg-rose-50 border border-rose-200 flex gap-2 text-xs text-rose-700"><AlertCircle className="w-4 h-4 shrink-0" /><span>{formError}</span></div>}
          <Select label="Batch" value={batchId} onChange={(e) => setBatchId(e.target.value)} options={batches.map((b) => ({ value: b.id, label: b.batchName }))} required />
          <div className="grid grid-cols-2 gap-3">
            <Select label="Subject" value={subjectId} onChange={(e) => setSubjectId(e.target.value)} options={[{ value: '', label: 'Optional' }, ...subjects.map((s) => ({ value: s.id, label: s.name }))]} />
            <Select label="Teacher" value={teacherId} onChange={(e) => setTeacherId(e.target.value)} options={[{ value: '', label: 'Optional' }, ...teachers.map((t) => ({ value: t.id, label: t.fullName }))]} />
          </div>
          <div className="grid grid-cols-3 gap-3">
            <Input label="Date" type="date" value={sessionDate} onChange={(e) => setSessionDate(e.target.value)} required />
            <Input label="Start Time" type="time" value={startTime} onChange={(e) => setStartTime(e.target.value)} required />
            <Input label="End Time" type="time" value={endTime} onChange={(e) => setEndTime(e.target.value)} required />
          </div>
          <Input label="Topic" value={topic} onChange={(e) => setTopic(e.target.value)} placeholder="e.g. Kinematics Chapter 2" />
          <div className="pt-2 flex justify-end gap-2">
            <Button type="button" variant="outline" onClick={() => setCreateOpen(false)}>Cancel</Button>
            <Button type="submit" variant="primary" isLoading={isSavingSession}>Schedule</Button>
          </div>
        </form>
      </Modal>
    </div>
  );
};

export default TuitionAttendancePage;
