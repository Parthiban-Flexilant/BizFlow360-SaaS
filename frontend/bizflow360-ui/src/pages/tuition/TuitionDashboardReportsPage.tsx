import React, { useCallback, useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  BarChart3, BookOpen, Layers, Users, CalendarCheck,
  Receipt, AlertTriangle, Loader2, UserCheck, Plus, Download, Printer,
} from 'lucide-react';
import { Card } from '../../components/common/Card';
import { Select } from '../../components/common/Select';
import { Input } from '../../components/common/Input';
import { Button } from '../../components/common/Button';
import { Badge } from '../../components/common/Badge';
import { ErrorState } from '../../components/feedback/ErrorState';
import { tuitionService } from '../../api/services/tuitionService';
import type {
  TuitionBranchDto,
  TuitionCourseEnrollmentMetric,
  TuitionCourseRevenueRowDto,
  TuitionDashboardDto,
  TuitionMasterDto,
  TuitionOutstandingInvoiceReportDto,
  TuitionPartialPaymentInvoiceDto,
} from '../../api/types/tuition';

export const TuitionDashboardReportsPage: React.FC = () => {
  const navigate = useNavigate();
  const [dashboard, setDashboard] = useState<TuitionDashboardDto | null>(null);
  const [enrollmentSummary, setEnrollmentSummary] = useState<TuitionCourseEnrollmentMetric[]>([]);
  const [outstanding, setOutstanding] = useState<TuitionOutstandingInvoiceReportDto[]>([]);
  const [partialPayments, setPartialPayments] = useState<TuitionPartialPaymentInvoiceDto[]>([]);
  const [courseRevenue, setCourseRevenue] = useState<TuitionCourseRevenueRowDto[]>([]);
  const [branches, setBranches] = useState<TuitionBranchDto[]>([]);
  const [academicYears, setAcademicYears] = useState<TuitionMasterDto[]>([]);
  const [branchId, setBranchId] = useState('');
  const [academicYearId, setAcademicYearId] = useState('');
  const [asOfDate, setAsOfDate] = useState('');
  const [exportType, setExportType] = useState('pending-fees');
  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  useEffect(() => {
    const controller = new AbortController();
    Promise.all([
      tuitionService.getBranches(controller.signal),
      tuitionService.getMasters('academic-years', { includeInactive: false }, controller.signal),
    ]).then(([b, ay]) => {
      if (b.success && b.data) setBranches(b.data);
      if (ay.success && ay.data) setAcademicYears(ay.data);
    }).catch(() => {});
    return () => controller.abort();
  }, []);

  const loadAll = useCallback(async (signal?: AbortSignal) => {
    setIsLoading(true);
    setLoadError(null);
    try {
      const [dashRes, enrRes, outRes, revRes, partRes] = await Promise.all([
        tuitionService.getDashboard({ branchId: branchId || undefined, academicYearId: academicYearId || undefined, asOfDate: asOfDate || undefined }, signal),
        tuitionService.getEnrollmentSummary(signal),
        tuitionService.getOutstandingReport(false, signal),
        tuitionService.getCourseRevenueReport(signal).catch(() => ({ success: false, data: [] })),
        tuitionService.getPartialPaymentsReport(signal).catch(() => ({ success: false, data: [] })),
      ]);
      if (!dashRes.success || !dashRes.data) throw new Error(dashRes.message || 'Unable to load Tuition dashboard.');
      setDashboard(dashRes.data);
      if (enrRes.success && enrRes.data) setEnrollmentSummary(enrRes.data);
      if (outRes.success && outRes.data) setOutstanding(outRes.data);
      if (revRes.success && revRes.data) setCourseRevenue(revRes.data);
      if (partRes.success && partRes.data) setPartialPayments(partRes.data);
    } catch (err: unknown) {
      if ((err as { isCanceled?: boolean })?.isCanceled) return;
      setLoadError(err instanceof Error ? err.message : 'Failed to load dashboard.');
    } finally {
      setIsLoading(false);
    }
  }, [branchId, academicYearId, asOfDate]);

  useEffect(() => {
    const controller = new AbortController();
    void loadAll(controller.signal);
    return () => controller.abort();
  }, [loadAll]);

  const handleExport = async (format: 'pdf' | 'excel') => {
    const blob = await tuitionService.exportReport(format, exportType);
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `tuition-${exportType}.${format === 'pdf' ? 'pdf' : 'csv'}`;
    a.click();
    URL.revokeObjectURL(url);
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
            <BarChart3 className="w-6 h-6 text-blue-600" />
            Tuition Dashboard &amp; Reports
          </h1>
          <p className="text-sm text-slate-500 mt-1">Real-time organization-scoped KPIs, collections, attendance, and enrollment analytics.</p>
        </div>
        <div className="flex flex-wrap items-center gap-2 print:hidden">
          <select aria-label="Export Report Type" value={exportType} onChange={(e) => setExportType(e.target.value)} className="rounded-xl border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-1.5 text-xs">
            <option value="pending-fees">Pending Fees</option>
            <option value="student-list">Student List</option>
            <option value="batch-students">Batch Students</option>
            <option value="course-revenue">Course Revenue</option>
          </select>
          <Button size="sm" variant="outline" leftIcon={<Download className="w-3.5 h-3.5" />} onClick={() => void handleExport('pdf')}>Export PDF</Button>
          <Button size="sm" variant="outline" leftIcon={<Download className="w-3.5 h-3.5" />} onClick={() => void handleExport('excel')}>Export Excel</Button>
          <Button size="sm" variant="outline" leftIcon={<Printer className="w-3.5 h-3.5" />} onClick={() => window.print()}>Print</Button>
        </div>
      </div>

      {/* Quick Actions */}
      <div className="flex flex-wrap gap-2 print:hidden">
        <Button size="sm" variant="primary" leftIcon={<Plus className="w-3.5 h-3.5" />} onClick={() => navigate('/tuition/students')}>Add Student</Button>
        <Button size="sm" variant="outline" onClick={() => navigate('/tuition/attendance')}>Take Attendance</Button>
        <Button size="sm" variant="outline" onClick={() => navigate('/tuition/payments')}>Collect Fees</Button>
        <Button size="sm" variant="outline" onClick={() => navigate('/tuition/fees')}>View Pending Fees</Button>
        <Button size="sm" variant="outline" onClick={() => navigate('/tuition/batches')}>Add Batch</Button>
        <Button size="sm" variant="outline" onClick={() => navigate('/tuition/exams')}>Enter Exam Marks</Button>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-3 gap-3 max-w-3xl print:hidden">
        <Select
          label="Branch Filter"
          value={branchId}
          onChange={(e) => setBranchId(e.target.value)}
          options={[{ value: '', label: 'All Branches' }, ...branches.map((b) => ({ value: b.id, label: b.name }))]}
        />
        <Select
          label="Academic Year Filter"
          value={academicYearId}
          onChange={(e) => setAcademicYearId(e.target.value)}
          options={[{ value: '', label: 'All Academic Years' }, ...academicYears.map((y) => ({ value: y.id, label: y.name }))]}
        />
        <Input label="As of Date" type="date" value={asOfDate} onChange={(e) => setAsOfDate(e.target.value)} />
      </div>

      {loadError ? (
        <ErrorState title="Unable to load Tuition dashboard" message={loadError} onRetry={() => void loadAll()} />
      ) : isLoading || !dashboard ? (
        <Card><div role="status" className="py-12 flex justify-center gap-2 text-slate-500"><Loader2 className="w-5 h-5 animate-spin text-blue-600" /><span>Loading analytics...</span></div></Card>
      ) : (
        <>
          <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-5 gap-3">
            <Card><p className="text-xs text-slate-500">Active Students</p><p className="text-2xl font-bold mt-1">{dashboard.activeStudents}</p><p className="text-[11px] text-slate-400">New: {dashboard.newAdmissionsThisMonth}</p></Card>
            <Card><p className="text-xs text-slate-500">Active Teachers</p><p className="text-2xl font-bold mt-1">{dashboard.activeTeachers}</p><UserCheck className="w-4 h-4 text-blue-600 mt-1" /></Card>
            <Card><p className="text-xs text-slate-500">Courses &amp; Batches</p><p className="text-2xl font-bold mt-1">{dashboard.activeCourses} / {dashboard.activeBatches}</p><Layers className="w-4 h-4 text-indigo-600 mt-1" /></Card>
            <Card><p className="text-xs text-slate-500">Month Collection</p><p className="text-2xl font-bold mt-1 text-emerald-700">{dashboard.monthlyFeeCollection.toFixed(2)}</p><Receipt className="w-4 h-4 text-emerald-600 mt-1" /></Card>
            <Card><p className="text-xs text-slate-500">Month Pending / Total Due</p><p className="text-xl font-bold mt-1 text-rose-600">{(dashboard.currentMonthPendingFees ?? dashboard.pendingFees).toFixed(2)}</p><p className="text-[11px] text-slate-400">Total Outstanding: {dashboard.pendingFees.toFixed(2)}</p></Card>
          </div>

          <div className="grid grid-cols-2 sm:grid-cols-4 gap-3">
            <Card><p className="text-xs text-slate-500">Today Present</p><p className="text-2xl font-bold mt-1 text-emerald-600">{dashboard.todayAttendancePresent}</p></Card>
            <Card><p className="text-xs text-slate-500">Today Absent</p><p className="text-2xl font-bold mt-1 text-rose-600">{dashboard.todayAttendanceAbsent ?? Math.max(0, dashboard.todayAttendanceTotal - dashboard.todayAttendancePresent)}</p></Card>
            <Card><p className="text-xs text-slate-500">Today Attendance %</p><p className="text-2xl font-bold mt-1">{dashboard.todayAttendancePercentage}%</p><CalendarCheck className="w-4 h-4 text-emerald-600 mt-1" /></Card>
            <Card><p className="text-xs text-slate-500">Overdue Fees</p><p className="text-2xl font-bold mt-1 text-amber-600">{dashboard.overdueFees.toFixed(2)}</p></Card>
          </div>

          <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
            <Card title="Course & Batch Enrollment Report" description="Active student capacity utilization">
              {enrollmentSummary.length === 0 ? (
                <p className="text-xs text-slate-500">No active batches found.</p>
              ) : (
                <div className="space-y-2 text-xs">
                  {enrollmentSummary.map((row) => (
                    <div key={row.batchId} className="p-2.5 rounded-lg bg-slate-50 dark:bg-slate-800/50 flex justify-between items-center">
                      <span><BookOpen className="w-3.5 h-3.5 inline mr-1.5 text-blue-600" /><strong>{row.courseName}</strong> — {row.batchName}</span>
                      <Badge variant="brand" size="sm"><Users className="w-3 h-3 inline mr-1" />{row.activeStudentsCount}/{row.maxCapacity}</Badge>
                    </div>
                  ))}
                </div>
              )}
            </Card>

            <Card title="Outstanding & Overdue Fees Report" description={`Open invoices: ${outstanding.length}`}>
              {outstanding.length === 0 ? (
                <p className="text-xs text-slate-500">No pending fee balances.</p>
              ) : (
                <div className="space-y-2 text-xs">
                  {outstanding.slice(0, 10).map((inv) => (
                    <div key={inv.invoiceId} className="p-2.5 rounded-lg border border-slate-200 dark:border-slate-800 flex justify-between items-center">
                      <div>
                        <p className="font-semibold">{inv.studentName} ({inv.invoiceNumber})</p>
                        <p className="text-slate-400">Due: {inv.dueDate}</p>
                      </div>
                      <div className="text-right">
                        <strong className="text-slate-900 dark:text-slate-100">{inv.balanceAmount.toFixed(2)}</strong>
                        {inv.isOverdue && (
                          <div className="text-rose-600 text-[10px] flex items-center justify-end gap-1"><AlertTriangle className="w-3 h-3" />Overdue</div>
                        )}
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </Card>
          </div>

          <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
            <Card title="Partial Payments Report" description={`Partially paid invoices: ${partialPayments.length}`}>
              {partialPayments.length === 0 ? (
                <p className="text-xs text-slate-500">No partial payment balances.</p>
              ) : (
                <div className="space-y-2 text-xs">
                  {partialPayments.slice(0, 10).map((p) => (
                    <div key={p.invoiceId} className="p-2.5 rounded-lg border border-slate-200 dark:border-slate-800 flex justify-between items-center">
                      <div><p className="font-semibold">{p.studentName} ({p.invoiceNumber})</p><p className="text-slate-400">Paid {p.paidAmount.toFixed(2)} / {p.grandTotal.toFixed(2)}</p></div>
                      <Badge variant="warning">Balance: {p.balanceAmount.toFixed(2)}</Badge>
                    </div>
                  ))}
                </div>
              )}
            </Card>

            <Card title="Course-wise Revenue Report">
              {courseRevenue.length === 0 ? (
                <p className="text-xs text-slate-500">No billing items recorded yet.</p>
              ) : (
                <div className="space-y-2 text-xs">
                  {courseRevenue.slice(0, 10).map((r) => (
                    <div key={r.courseOrDescription} className="p-2.5 rounded-lg bg-slate-50 dark:bg-slate-800/50 flex justify-between items-center">
                      <span className="font-medium">{r.courseOrDescription} ({r.invoiceItemCount})</span>
                      <span>Collected: <strong>{r.totalCollected.toFixed(2)}</strong> / {r.totalBilled.toFixed(2)}</span>
                    </div>
                  ))}
                </div>
              )}
            </Card>
          </div>
        </>
      )}
    </div>
  );
};

export default TuitionDashboardReportsPage;
