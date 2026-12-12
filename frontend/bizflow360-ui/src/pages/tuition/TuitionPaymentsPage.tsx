import React, { useCallback, useEffect, useState } from 'react';
import { CreditCard, Plus, RotateCcw, Loader2, AlertCircle, Download, Printer, Share2 } from 'lucide-react';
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
  TuitionInvoiceStatus,
  TuitionPaymentStatus,
  type TuitionInvoiceDto,
  type TuitionMasterDto,
  type TuitionPaymentDto,
  type TuitionStudentSummaryDto,
} from '../../api/types/tuition';

const PAY_STATUS_META: Record<TuitionPaymentStatus, { label: string; variant: 'success' | 'danger' | 'neutral' }> = {
  [TuitionPaymentStatus.Posted]: { label: 'Posted', variant: 'success' },
  [TuitionPaymentStatus.Reversed]: { label: 'Reversed', variant: 'danger' },
  [TuitionPaymentStatus.Void]: { label: 'Void', variant: 'neutral' },
};

export const TuitionPaymentsPage: React.FC = () => {
  const { success, error: toastError } = useToast();

  const [payments, setPayments] = useState<TuitionPaymentDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const pageSize = 10;

  const [students, setStudents] = useState<TuitionStudentSummaryDto[]>([]);
  const [paymentMethods, setPaymentMethods] = useState<TuitionMasterDto[]>([]);
  const [studentInvoices, setStudentInvoices] = useState<TuitionInvoiceDto[]>([]);

  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  // Record Payment Modal
  const [modalOpen, setModalOpen] = useState(false);
  const [studentId, setStudentId] = useState('');
  const [paymentMethodId, setPaymentMethodId] = useState('');
  const [amount, setAmount] = useState('');
  const [selectedInvoiceId, setSelectedInvoiceId] = useState('');
  const [referenceNumber, setReferenceNumber] = useState('');
  const [formError, setFormError] = useState<string | null>(null);
  const [isSaving, setIsSaving] = useState(false);

  useEffect(() => {
    const controller = new AbortController();
    Promise.all([
      tuitionService.getStudents({ includeInactive: false, page: 1, pageSize: 100 }, controller.signal),
      tuitionService.getMasters('payment-methods', { includeInactive: false }, controller.signal),
    ]).then(([s, pm]) => {
      if (s.success && s.data) setStudents(s.data.items);
      if (pm.success && pm.data) setPaymentMethods(pm.data);
    }).catch(() => {});
    return () => controller.abort();
  }, []);

  const loadPayments = useCallback(async (signal?: AbortSignal) => {
    setIsLoading(true);
    setLoadError(null);
    try {
      const res = await tuitionService.getPayments({ page, pageSize }, signal);
      if (!res.success || !res.data) throw new Error(res.message || 'Failed to load payments.');
      setPayments(res.data.items);
      setTotalCount(res.data.totalCount);
    } catch (err: unknown) {
      if ((err as { isCanceled?: boolean })?.isCanceled) return;
      setLoadError(err instanceof Error ? err.message : 'Unable to load payments.');
    } finally {
      setIsLoading(false);
    }
  }, [page]);

  useEffect(() => {
    const controller = new AbortController();
    void loadPayments(controller.signal);
    return () => controller.abort();
  }, [loadPayments]);

  const loadOpenInvoicesForStudent = async (sid: string) => {
    setStudentId(sid);
    setSelectedInvoiceId('');
    setStudentInvoices([]);
    if (!sid) return;
    try {
      const res = await tuitionService.getInvoices({ studentId: sid, page: 1, pageSize: 50 });
      if (res.success && res.data) {
        const open = res.data.items.filter(
          (i) => i.balanceAmount > 0 && (i.invoiceStatus === TuitionInvoiceStatus.Issued || i.invoiceStatus === TuitionInvoiceStatus.PartiallyPaid)
        );
        setStudentInvoices(open);
        if (open[0]) setSelectedInvoiceId(open[0].id);
      }
    } catch {
      // ignore
    }
  };

  const handleRecordPayment = async (e: React.FormEvent) => {
    e.preventDefault();
    if (isSaving) return;
    setFormError(null);
    const amt = Number(amount);
    if (!studentId || !paymentMethodId || Number.isNaN(amt) || amt <= 0) {
      setFormError('Student, payment method, and amount > 0 are required.');
      return;
    }

    setIsSaving(true);
    try {
      const res = await tuitionService.recordPayment({
        studentId,
        paymentMethodId,
        amount: amt,
        referenceNumber: referenceNumber.trim() || null,
        allocations: selectedInvoiceId ? [{ invoiceId: selectedInvoiceId, amount: amt }] : [],
      });
      if (!res.success || !res.data) throw new Error(res.message || 'Payment failed.');
      success('Payment recorded', `${res.data.paymentNumber} — ${res.data.amount.toFixed(2)}`);
      setModalOpen(false);
      await loadPayments();
    } catch (err: unknown) {
      setFormError(err instanceof Error ? err.message : 'Unable to record payment.');
    } finally {
      setIsSaving(false);
    }
  };

  const handleReverse = async (p: TuitionPaymentDto) => {
    if (!window.confirm(`Reverse payment ${p.paymentNumber}? Linked invoice balances will be restored.`)) return;
    try {
      const res = await tuitionService.reversePayment(p.id, TuitionPaymentStatus.Reversed, 'Reversed by admin');
      if (!res.success) throw new Error(res.message || 'Reversal failed.');
      success('Payment reversed', p.paymentNumber);
      await loadPayments();
    } catch (err: unknown) {
      toastError('Reversal failed', err instanceof Error ? err.message : 'Unable to reverse payment.');
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
            <CreditCard className="w-6 h-6 text-blue-600" />
            Payments &amp; Allocations
          </h1>
          <p className="text-sm text-slate-500 mt-1">Record partial or full fee payments, allocate to invoices, and manage reversals.</p>
        </div>
        <Button
          variant="primary"
          leftIcon={<Plus className="w-4 h-4" />}
          onClick={() => {
            const firstStudent = students[0]?.id ?? '';
            setPaymentMethodId(paymentMethods[0]?.id ?? '');
            setAmount('');
            setReferenceNumber('');
            setFormError(null);
            setModalOpen(true);
            if (firstStudent) void loadOpenInvoicesForStudent(firstStudent);
          }}
        >
          Record Payment
        </Button>
      </div>

      {loadError ? <ErrorState title="Unable to load payments" message={loadError} onRetry={() => void loadPayments()} /> : isLoading ? (
        <Card><div role="status" className="py-10 flex justify-center gap-2 text-slate-500"><Loader2 className="w-5 h-5 animate-spin text-blue-600" /><span>Loading payments...</span></div></Card>
      ) : payments.length === 0 ? (
        <EmptyState title="No payments recorded" description="Record student fee payments using Cash, UPI, Card, or Bank Transfer." actionLabel="Record Payment" onAction={() => setModalOpen(true)} />
      ) : (
        <div className="space-y-3">
          {payments.map((p) => {
            const meta = PAY_STATUS_META[p.paymentStatus];
            return (
              <Card key={p.id}>
                <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
                  <div>
                    <div className="flex items-center gap-2 flex-wrap">
                      <span className="font-mono text-xs font-bold text-blue-600">{p.paymentNumber}</span>
                      <h2 className="text-sm font-semibold">{p.studentName} ({p.admissionNumber})</h2>
                      <Badge variant="brand" size="sm">{p.paymentMethodName}</Badge>
                      <Badge variant={meta.variant} size="sm">{meta.label}</Badge>
                    </div>
                    <p className="text-xs text-slate-500 mt-1">
                      Amount: <strong>{p.amount.toFixed(2)}</strong> • Allocated: {p.allocatedAmount.toFixed(2)} • Unallocated: {p.unallocatedAmount.toFixed(2)}
                      {p.referenceNumber ? ` • Ref: ${p.referenceNumber}` : ''}
                    </p>
                  </div>
                  {p.paymentStatus === TuitionPaymentStatus.Posted && (
                    <div className="flex flex-wrap gap-1.5">
                      <Button
                        size="sm"
                        variant="outline"
                        leftIcon={<Download className="w-3.5 h-3.5" />}
                        onClick={async () => {
                          const blob = await tuitionService.downloadPaymentReceiptPdf(p.id);
                          const url = URL.createObjectURL(blob);
                          const a = document.createElement('a');
                          a.href = url;
                          a.download = `Receipt-${p.paymentNumber}.pdf`;
                          a.click();
                          URL.revokeObjectURL(url);
                        }}
                      >
                        PDF Receipt
                      </Button>
                      <Button size="sm" variant="outline" leftIcon={<Printer className="w-3.5 h-3.5" />} onClick={() => window.print()}>
                        Print
                      </Button>
                      <Button
                        size="sm"
                        variant="outline"
                        leftIcon={<Share2 className="w-3.5 h-3.5" />}
                        onClick={async () => {
                          const st = students.find((s) => s.id === p.studentId);
                          const phone = (st?.phoneNumber ?? '').replace(/\D/g, '');
                          const msg = `Fee Receipt ${p.paymentNumber}: Received ${p.amount.toFixed(2)} for ${p.studentName} (${p.admissionNumber}) via ${p.paymentMethodName}.`;
                          await tuitionService.logCommunication({
                            studentId: p.studentId,
                            recipientName: p.studentName,
                            recipientPhone: st?.phoneNumber ?? 'N/A',
                            channel: 'WhatsAppManual',
                            category: 'FeeReceipt',
                            messagePreview: msg,
                            referenceId: p.paymentNumber,
                          }).catch(() => {});
                          window.open(`https://wa.me/${phone}?text=${encodeURIComponent(msg)}`, '_blank', 'noopener,noreferrer');
                        }}
                      >
                        WhatsApp
                      </Button>
                      <Button size="sm" variant="outline" leftIcon={<RotateCcw className="w-3.5 h-3.5 text-rose-500" />} onClick={() => void handleReverse(p)}>
                        Reverse
                      </Button>
                    </div>
                  )}
                </div>
              </Card>
            );
          })}
          <Pagination currentPage={page} totalPages={Math.max(1, Math.ceil(totalCount / pageSize))} totalItems={totalCount} pageSize={pageSize} onPageChange={setPage} />
        </div>
      )}

      <Modal isOpen={modalOpen} onClose={() => !isSaving && setModalOpen(false)} title="Record Student Payment">
        <form onSubmit={handleRecordPayment} className="space-y-4" noValidate>
          {formError && <div role="alert" className="p-3 rounded-xl bg-rose-50 border border-rose-200 flex gap-2 text-xs text-rose-700"><AlertCircle className="w-4 h-4 shrink-0" /><span>{formError}</span></div>}
          <Select label="Student" value={studentId} onChange={(e) => void loadOpenInvoicesForStudent(e.target.value)} options={students.map((s) => ({ value: s.id, label: `${s.studentName} (${s.admissionNumber})` }))} required />
          <Select label="Payment Method" value={paymentMethodId} onChange={(e) => setPaymentMethodId(e.target.value)} options={paymentMethods.map((m) => ({ value: m.id, label: m.name }))} required />
          <Select
            label="Allocate to Open Invoice (Optional)"
            value={selectedInvoiceId}
            onChange={(e) => setSelectedInvoiceId(e.target.value)}
            options={[
              { value: '', label: 'Advance / Unallocated' },
              ...studentInvoices.map((i) => ({ value: i.id, label: `${i.invoiceNumber} (Bal: ${i.balanceAmount.toFixed(2)})` })),
            ]}
          />
          <div className="grid grid-cols-2 gap-3">
            <Input label="Amount" type="number" step="0.01" value={amount} onChange={(e) => setAmount(e.target.value)} required />
            <Input label="Reference #" value={referenceNumber} onChange={(e) => setReferenceNumber(e.target.value)} placeholder="UTR / Receipt" />
          </div>
          <div className="pt-2 flex justify-end gap-2">
            <Button type="button" variant="outline" onClick={() => setModalOpen(false)}>Cancel</Button>
            <Button type="submit" variant="primary" isLoading={isSaving}>Record Payment</Button>
          </div>
        </form>
      </Modal>
    </div>
  );
};

export default TuitionPaymentsPage;
