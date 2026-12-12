import React, { useCallback, useEffect, useState } from 'react';
import { Receipt, Plus, FileText, Loader2, AlertCircle, Printer, Share2 } from 'lucide-react';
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
  TuitionBillingCycle,
  TuitionInvoiceStatus,
  type TuitionCourseDto,
  type TuitionFeePlanDto,
  type TuitionInvoiceDto,
  type TuitionMasterDto,
  type TuitionStudentSummaryDto,
} from '../../api/types/tuition';

const INVOICE_STATUS_META: Record<TuitionInvoiceStatus, { label: string; variant: 'neutral' | 'brand' | 'warning' | 'success' | 'danger' }> = {
  [TuitionInvoiceStatus.Draft]: { label: 'Draft', variant: 'neutral' },
  [TuitionInvoiceStatus.Issued]: { label: 'Issued', variant: 'brand' },
  [TuitionInvoiceStatus.PartiallyPaid]: { label: 'Partially Paid', variant: 'warning' },
  [TuitionInvoiceStatus.Paid]: { label: 'Paid', variant: 'success' },
  [TuitionInvoiceStatus.Cancelled]: { label: 'Cancelled', variant: 'danger' },
  [TuitionInvoiceStatus.Void]: { label: 'Void', variant: 'danger' },
};

export const TuitionFeesInvoicesPage: React.FC = () => {
  const { success, error: toastError } = useToast();

  const [invoices, setInvoices] = useState<TuitionInvoiceDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const pageSize = 10;
  const [statusFilter, setStatusFilter] = useState<'' | TuitionInvoiceStatus>('');
  const [feePlans, setFeePlans] = useState<TuitionFeePlanDto[]>([]);
  const [students, setStudents] = useState<TuitionStudentSummaryDto[]>([]);
  const [courses, setCourses] = useState<TuitionCourseDto[]>([]);
  const [feeTypes, setFeeTypes] = useState<TuitionMasterDto[]>([]);

  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  // WhatsApp Reminder Modal
  const [reminderInv, setReminderInv] = useState<TuitionInvoiceDto | null>(null);
  const [reminderPhone, setReminderPhone] = useState('');
  const [reminderMessage, setReminderMessage] = useState('');

  // Consolidated Monthly Invoice Modal
  const [invModalOpen, setInvModalOpen] = useState(false);
  const [invStudentId, setInvStudentId] = useState('');
  const [billingMonth, setBillingMonth] = useState(new Date().toISOString().slice(0, 7));
  const [discountAmount, setDiscountAmount] = useState('0');
  const [taxAmount, setTaxAmount] = useState('0');
  const [formError, setFormError] = useState<string | null>(null);
  const [isGenerating, setIsGenerating] = useState(false);

  // Fee Plan Modal
  const [planModalOpen, setPlanModalOpen] = useState(false);
  const [planName, setPlanName] = useState('');
  const [planCourseId, setPlanCourseId] = useState('');
  const [planFeeTypeId, setPlanFeeTypeId] = useState('');
  const [planAmount, setPlanAmount] = useState('');
  const [isSavingPlan, setIsSavingPlan] = useState(false);

  useEffect(() => {
    const controller = new AbortController();
    Promise.all([
      tuitionService.getStudents({ includeInactive: false, page: 1, pageSize: 100 }, controller.signal),
      tuitionService.getCourses({ includeInactive: false, page: 1, pageSize: 100 }, controller.signal),
      tuitionService.getMasters('fee-types', { includeInactive: false }, controller.signal),
      tuitionService.getFeePlans({ includeInactive: false, page: 1, pageSize: 50 }, controller.signal),
    ]).then(([s, c, ft, fp]) => {
      if (s.success && s.data) setStudents(s.data.items);
      if (c.success && c.data) setCourses(c.data.items);
      if (ft.success && ft.data) setFeeTypes(ft.data);
      if (fp.success && fp.data) setFeePlans(fp.data.items);
    }).catch(() => {});
    return () => controller.abort();
  }, []);

  const loadInvoices = useCallback(async (signal?: AbortSignal) => {
    setIsLoading(true);
    setLoadError(null);
    try {
      const res = await tuitionService.getInvoices({ status: statusFilter, page, pageSize }, signal);
      if (!res.success || !res.data) throw new Error(res.message || 'Failed to load invoices.');
      setInvoices(res.data.items);
      setTotalCount(res.data.totalCount);
    } catch (err: unknown) {
      if ((err as { isCanceled?: boolean })?.isCanceled) return;
      setLoadError(err instanceof Error ? err.message : 'Unable to load invoices.');
    } finally {
      setIsLoading(false);
    }
  }, [statusFilter, page]);

  useEffect(() => {
    const controller = new AbortController();
    void loadInvoices(controller.signal);
    return () => controller.abort();
  }, [loadInvoices]);

  const handleGenerateConsolidated = async (e: React.FormEvent) => {
    e.preventDefault();
    if (isGenerating) return;
    setFormError(null);
    if (!invStudentId || !billingMonth) {
      setFormError('Student and billing month (YYYY-MM) are required.');
      return;
    }
    setIsGenerating(true);
    try {
      const res = await tuitionService.generateConsolidatedMonthlyInvoice({
        studentId: invStudentId,
        billingMonth,
        discountAmount: Number(discountAmount) || 0,
        taxAmount: Number(taxAmount) || 0,
        issueImmediately: true,
      });
      if (!res.success || !res.data) throw new Error(res.message || 'Generation failed.');
      success('Invoice generated', `${res.data.invoiceNumber} — Total: ${res.data.grandTotal.toFixed(2)}`);
      setInvModalOpen(false);
      await loadInvoices();
    } catch (err: unknown) {
      setFormError(err instanceof Error ? err.message : 'Unable to generate consolidated invoice.');
    } finally {
      setIsGenerating(false);
    }
  };

  const handleCreateFeePlan = async (e: React.FormEvent) => {
    e.preventDefault();
    if (isSavingPlan) return;
    setFormError(null);
    if (!planName.trim() || !planFeeTypeId || Number(planAmount) < 0) {
      setFormError('Plan name, fee type, and valid amount are required.');
      return;
    }
    setIsSavingPlan(true);
    try {
      const res = await tuitionService.createFeePlan({
        planName: planName.trim(),
        courseId: planCourseId || null,
        feeTypeId: planFeeTypeId,
        amount: Number(planAmount) || 0,
        billingCycle: TuitionBillingCycle.Monthly,
      });
      if (!res.success || !res.data) throw new Error(res.message || 'Save failed.');
      success('Fee plan created', res.data.planName);
      setFeePlans((prev) => [...prev, res.data!]);
      setPlanModalOpen(false);
    } catch (err: unknown) {
      setFormError(err instanceof Error ? err.message : 'Failed to create fee plan.');
    } finally {
      setIsSavingPlan(false);
    }
  };

  const handleVoid = async (inv: TuitionInvoiceDto) => {
    if (!window.confirm(`Void invoice ${inv.invoiceNumber}?`)) return;
    try {
      const res = await tuitionService.cancelOrVoidInvoice(inv.id, TuitionInvoiceStatus.Void, 'Voided by admin');
      if (!res.success) throw new Error(res.message || 'Void failed.');
      success('Invoice voided', inv.invoiceNumber);
      await loadInvoices();
    } catch (err: unknown) {
      toastError('Void failed', err instanceof Error ? err.message : 'Unable to void invoice.');
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 print:hidden">
        <div>
          <h1 className="text-2xl font-bold text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
            <Receipt className="w-6 h-6 text-blue-600" />
            Fees &amp; Invoices
          </h1>
          <p className="text-sm text-slate-500 mt-1">Manage fee plans and generate consolidated monthly or separate invoices.</p>
        </div>
        <div className="flex flex-wrap gap-2">
          <Button variant="outline" leftIcon={<Plus className="w-4 h-4" />} onClick={() => { setPlanName(''); setPlanCourseId(''); setPlanFeeTypeId(feeTypes[0]?.id ?? ''); setPlanAmount(''); setFormError(null); setPlanModalOpen(true); }}>
            New Fee Plan
          </Button>
          <Button variant="primary" leftIcon={<FileText className="w-4 h-4" />} onClick={() => { setInvStudentId(students[0]?.id ?? ''); setDiscountAmount('0'); setTaxAmount('0'); setFormError(null); setInvModalOpen(true); }}>
            Consolidated Monthly Bill
          </Button>
        </div>
      </div>

      <div className="flex flex-wrap items-center justify-between gap-3 print:hidden">
        <div className="max-w-xs w-full">
          <Select
            label="Invoice Status"
            value={String(statusFilter)}
            onChange={(e) => { setStatusFilter(e.target.value ? Number(e.target.value) as TuitionInvoiceStatus : ''); setPage(1); }}
            options={[
              { value: '', label: 'All Statuses' },
              { value: String(TuitionInvoiceStatus.Draft), label: 'Draft' },
              { value: String(TuitionInvoiceStatus.Issued), label: 'Issued' },
              { value: String(TuitionInvoiceStatus.PartiallyPaid), label: 'Partially Paid' },
              { value: String(TuitionInvoiceStatus.Paid), label: 'Paid' },
              { value: String(TuitionInvoiceStatus.Void), label: 'Void' },
            ]}
          />
        </div>
        <div className="text-xs text-slate-500">Active Fee Plans: <strong>{feePlans.length}</strong></div>
      </div>

      {loadError ? <ErrorState title="Unable to load invoices" message={loadError} onRetry={() => void loadInvoices()} /> : isLoading ? (
        <Card><div role="status" className="py-10 flex justify-center gap-2 text-slate-500"><Loader2 className="w-5 h-5 animate-spin text-blue-600" /><span>Loading invoices...</span></div></Card>
      ) : invoices.length === 0 ? (
        <EmptyState title="No invoices found" description="Generate a consolidated monthly invoice for any enrolled student." actionLabel="Generate Consolidated Bill" onAction={() => setInvModalOpen(true)} />
      ) : (
        <div className="space-y-3">
          {invoices.map((inv) => {
            const meta = INVOICE_STATUS_META[inv.invoiceStatus];
            return (
              <Card key={inv.id}>
                <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
                  <div>
                    <div className="flex items-center gap-2 flex-wrap">
                      <span className="font-mono text-xs font-bold text-blue-600">{inv.invoiceNumber}</span>
                      <h2 className="text-sm font-semibold">{inv.studentName} ({inv.admissionNumber})</h2>
                      <Badge variant={meta.variant} size="sm">{meta.label}</Badge>
                      {inv.billingMonth && <Badge variant="neutral" size="sm">{inv.billingMonth}</Badge>}
                    </div>
                    <p className="text-xs text-slate-500 mt-1">
                      Items: {inv.items.length} • Due: {inv.dueDate} • Total: <strong>{inv.grandTotal.toFixed(2)}</strong> • Paid: {inv.paidAmount.toFixed(2)} • Balance: <strong>{inv.balanceAmount.toFixed(2)}</strong>
                    </p>
                  </div>
                  <div className="flex gap-1.5 print:hidden">
                    {inv.balanceAmount > 0 && (inv.invoiceStatus === TuitionInvoiceStatus.Issued || inv.invoiceStatus === TuitionInvoiceStatus.PartiallyPaid) && (
                      <Button
                        size="sm"
                        variant="outline"
                        leftIcon={<Share2 className="w-3.5 h-3.5" />}
                        onClick={() => {
                          const st = students.find((s) => s.id === inv.studentId);
                          setReminderInv(inv);
                          setReminderPhone(st?.phoneNumber ?? '');
                          setReminderMessage(
                            `Fee Reminder: Invoice ${inv.invoiceNumber} for ${inv.studentName} (${inv.admissionNumber}) has an outstanding balance of ${inv.balanceAmount.toFixed(2)} due on ${inv.dueDate}.`
                          );
                        }}
                      >
                        Remind
                      </Button>
                    )}
                    <Button size="sm" variant="outline" leftIcon={<Printer className="w-3.5 h-3.5" />} onClick={() => window.print()}>Print</Button>
                    {(inv.invoiceStatus === TuitionInvoiceStatus.Draft || inv.invoiceStatus === TuitionInvoiceStatus.Issued) && inv.paidAmount === 0 && (
                      <Button size="sm" variant="ghost" onClick={() => void handleVoid(inv)}>Void</Button>
                    )}
                  </div>
                </div>
              </Card>
            );
          })}
          <Pagination currentPage={page} totalPages={Math.max(1, Math.ceil(totalCount / pageSize))} totalItems={totalCount} pageSize={pageSize} onPageChange={setPage} />
        </div>
      )}

      <Modal isOpen={!!reminderInv} onClose={() => setReminderInv(null)} title="Send WhatsApp Fee Reminder">
        {reminderInv && (
          <div className="space-y-3">
            <Input label="Recipient Phone" value={reminderPhone} onChange={(e) => setReminderPhone(e.target.value)} required />
            <div>
              <label className="block text-xs font-medium mb-1">Reminder Message (Review before sending)</label>
              <textarea
                rows={4}
                value={reminderMessage}
                onChange={(e) => setReminderMessage(e.target.value)}
                className="w-full rounded-xl border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-2 text-sm"
              />
            </div>
            <div className="flex justify-end gap-2">
              <Button type="button" variant="outline" onClick={() => setReminderInv(null)}>Cancel</Button>
              <Button
                type="button"
                variant="primary"
                leftIcon={<Share2 className="w-4 h-4" />}
                onClick={async () => {
                  await tuitionService.logCommunication({
                    studentId: reminderInv.studentId,
                    recipientName: reminderInv.studentName,
                    recipientPhone: reminderPhone || 'N/A',
                    channel: 'WhatsAppManual',
                    category: 'FeeReminder',
                    messagePreview: reminderMessage,
                    referenceId: reminderInv.invoiceNumber,
                  }).catch(() => {});
                  const phone = reminderPhone.replace(/\D/g, '');
                  window.open(`https://wa.me/${phone}?text=${encodeURIComponent(reminderMessage)}`, '_blank', 'noopener,noreferrer');
                  setReminderInv(null);
                }}
              >
                Open WhatsApp
              </Button>
            </div>
          </div>
        )}
      </Modal>

      <Modal isOpen={invModalOpen} onClose={() => !isGenerating && setInvModalOpen(false)} title="Generate Consolidated Monthly Invoice">
        <form onSubmit={handleGenerateConsolidated} className="space-y-4" noValidate>
          {formError && <div role="alert" className="p-3 rounded-xl bg-rose-50 border border-rose-200 flex gap-2 text-xs text-rose-700"><AlertCircle className="w-4 h-4 shrink-0" /><span>{formError}</span></div>}
          <Select label="Student" value={invStudentId} onChange={(e) => setInvStudentId(e.target.value)} options={students.map((s) => ({ value: s.id, label: `${s.studentName} (${s.admissionNumber})` }))} required />
          <Input label="Billing Month (YYYY-MM)" type="month" value={billingMonth} onChange={(e) => setBillingMonth(e.target.value)} required />
          <div className="grid grid-cols-2 gap-3">
            <Input label="Discount Amount" type="number" step="0.01" value={discountAmount} onChange={(e) => setDiscountAmount(e.target.value)} />
            <Input label="Tax Amount" type="number" step="0.01" value={taxAmount} onChange={(e) => setTaxAmount(e.target.value)} />
          </div>
          <div className="pt-2 flex justify-end gap-2">
            <Button type="button" variant="outline" onClick={() => setInvModalOpen(false)}>Cancel</Button>
            <Button type="submit" variant="primary" isLoading={isGenerating}>Generate &amp; Issue</Button>
          </div>
        </form>
      </Modal>

      <Modal isOpen={planModalOpen} onClose={() => !isSavingPlan && setPlanModalOpen(false)} title="New Fee Plan">
        <form onSubmit={handleCreateFeePlan} className="space-y-4" noValidate>
          {formError && <div role="alert" className="p-3 rounded-xl bg-rose-50 border border-rose-200 flex gap-2 text-xs text-rose-700"><AlertCircle className="w-4 h-4 shrink-0" /><span>{formError}</span></div>}
          <Input label="Plan Name" value={planName} onChange={(e) => setPlanName(e.target.value)} required />
          <div className="grid grid-cols-2 gap-3">
            <Select label="Course" value={planCourseId} onChange={(e) => setPlanCourseId(e.target.value)} options={[{ value: '', label: 'Optional' }, ...courses.map((c) => ({ value: c.id, label: c.courseName }))]} />
            <Select label="Fee Type" value={planFeeTypeId} onChange={(e) => setPlanFeeTypeId(e.target.value)} options={feeTypes.map((ft) => ({ value: ft.id, label: ft.name }))} required />
          </div>
          <Input label="Amount" type="number" step="0.01" value={planAmount} onChange={(e) => setPlanAmount(e.target.value)} required />
          <div className="pt-2 flex justify-end gap-2">
            <Button type="button" variant="outline" onClick={() => setPlanModalOpen(false)}>Cancel</Button>
            <Button type="submit" variant="primary" isLoading={isSavingPlan}>Save Fee Plan</Button>
          </div>
        </form>
      </Modal>
    </div>
  );
};

export default TuitionFeesInvoicesPage;
