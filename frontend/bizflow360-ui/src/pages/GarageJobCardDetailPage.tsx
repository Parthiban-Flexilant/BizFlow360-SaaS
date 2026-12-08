import React, { useCallback, useEffect, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import {
  ArrowLeft,
  Wrench,
  Plus,
  Trash2,
  FileText,
  Printer,
  CreditCard,
  Clock,
  Loader2,
  AlertCircle,
  Save,
} from 'lucide-react';
import { Button } from '../components/common/Button';
import { Input } from '../components/common/Input';
import { Select } from '../components/common/Select';
import { Card } from '../components/common/Card';
import { Badge } from '../components/common/Badge';
import { ErrorState } from '../components/feedback/ErrorState';
import { garageService } from '../api/services/garageService';
import { useToast } from '../context/ToastContext';
import {
  GarageJobCardItemType,
  GarageJobCardStatus,
  GaragePaymentMethod,
  type GarageJobCardDetailDto,
  type GarageJobCardItemInput,
} from '../api/types/garage';
import {
  ALLOWED_STATUS_TRANSITIONS,
  ITEM_TYPE_LABELS,
  JOB_CARD_STATUS_META,
  PAYMENT_METHOD_LABELS,
  formatMoney,
  formatUtcDate,
  toLocalDateTimeInputValue,
  toUtcIsoOrNull,
} from '../utils/garageHelpers';

export const GarageJobCardDetailPage: React.FC = () => {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { success, error: toastError } = useToast();

  const [jobCard, setJobCard] = useState<GarageJobCardDetailDto | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  // Editable details state
  const [complaint, setComplaint] = useState('');
  const [diagnosis, setDiagnosis] = useState('');
  const [technicianName, setTechnicianName] = useState('');
  const [expectedDelivery, setExpectedDelivery] = useState('');
  const [items, setItems] = useState<GarageJobCardItemInput[]>([]);
  const [isSavingDetails, setIsSavingDetails] = useState(false);

  // Status transition state
  const [nextStatus, setNextStatus] = useState<string>('');
  const [statusNote, setStatusNote] = useState('');
  const [isUpdatingStatus, setIsUpdatingStatus] = useState(false);

  // Invoice generation state
  const [discountAmount, setDiscountAmount] = useState('0');
  const [taxAmount, setTaxAmount] = useState('0');
  const [isGeneratingInvoice, setIsGeneratingInvoice] = useState(false);

  // Payment recording state
  const [paymentAmount, setPaymentAmount] = useState('');
  const [paymentMethod, setPaymentMethod] = useState<GaragePaymentMethod>(GaragePaymentMethod.Cash);
  const [paymentReference, setPaymentReference] = useState('');
  const [isRecordingPayment, setIsRecordingPayment] = useState(false);
  const [actionError, setActionError] = useState<string | null>(null);

  const hydrateFromJobCard = (jc: GarageJobCardDetailDto) => {
    setJobCard(jc);
    setComplaint(jc.complaint);
    setDiagnosis(jc.diagnosis ?? '');
    setTechnicianName(jc.technicianName ?? '');
    setExpectedDelivery(toLocalDateTimeInputValue(jc.expectedDeliveryUtc));
    setItems(
      jc.items.map((i) => ({
        itemType: i.itemType,
        description: i.description,
        quantity: i.quantity,
        unitPrice: i.unitPrice,
      }))
    );
    const allowed = ALLOWED_STATUS_TRANSITIONS[jc.status] ?? [];
    setNextStatus(allowed.length > 0 ? String(allowed[0]) : '');
    setPaymentAmount(jc.balanceAmount > 0 ? String(jc.balanceAmount) : '');
  };

  const loadJobCard = useCallback(
    async (signal?: AbortSignal) => {
      if (!id) return;
      setIsLoading(true);
      setLoadError(null);
      setActionError(null);
      setDiscountAmount('0');
      setTaxAmount('0');
      setStatusNote('');
      setPaymentReference('');
      try {
        const res = await garageService.getJobCardById(id, signal);
        if (!res.success || !res.data) {
          throw new Error(res.message || 'Job card not found.');
        }
        hydrateFromJobCard(res.data);
      } catch (err: unknown) {
        if ((err as { isCanceled?: boolean })?.isCanceled) return;
        setLoadError(err instanceof Error ? err.message : 'Failed to load job card.');
      } finally {
        setIsLoading(false);
      }
    },
    [id]
  );

  useEffect(() => {
    const controller = new AbortController();
    void loadJobCard(controller.signal);
    return () => controller.abort();
  }, [loadJobCard]);

  const handleSaveDetails = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!jobCard || isSavingDetails) return;
    setActionError(null);

    if (!complaint.trim()) {
      setActionError('Complaint is required.');
      return;
    }

    for (const item of items) {
      if (!item.description.trim() || Number.isNaN(item.quantity) || item.quantity <= 0 || Number.isNaN(item.unitPrice) || item.unitPrice < 0) {
        setActionError('Each line item requires a description, quantity > 0, and unit price >= 0.');
        return;
      }
    }

    setIsSavingDetails(true);
    try {
      const res = await garageService.updateJobCard(jobCard.id, {
        complaint: complaint.trim(),
        diagnosis: diagnosis.trim() || null,
        technicianName: technicianName.trim() || null,
        expectedDeliveryUtc: toUtcIsoOrNull(expectedDelivery),
        items: items.map((i) => ({
          itemType: i.itemType,
          description: i.description.trim(),
          quantity: i.quantity,
          unitPrice: i.unitPrice,
        })),
      });
      if (!res.success || !res.data) throw new Error(res.message || 'Update failed.');
      hydrateFromJobCard(res.data);
      success('Job card updated', `${res.data.jobNumber} saved.`);
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Failed to update job card.';
      setActionError(msg);
      toastError('Update failed', msg);
    } finally {
      setIsSavingDetails(false);
    }
  };

  const handleTransitionStatus = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!jobCard || !nextStatus || isUpdatingStatus) return;
    setActionError(null);
    setIsUpdatingStatus(true);
    try {
      const res = await garageService.transitionJobCardStatus(jobCard.id, {
        status: Number(nextStatus) as GarageJobCardStatus,
        note: statusNote.trim() || null,
      });
      if (!res.success || !res.data) throw new Error(res.message || 'Status update failed.');
      setStatusNote('');
      hydrateFromJobCard(res.data);
      success('Status updated', `Job card is now ${JOB_CARD_STATUS_META[res.data.status].label}.`);
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Failed to update status.';
      setActionError(msg);
      toastError('Status update failed', msg);
    } finally {
      setIsUpdatingStatus(false);
    }
  };

  const handleGenerateInvoice = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!jobCard || isGeneratingInvoice) return;
    setActionError(null);

    const parsedDiscount = Number(discountAmount || '0');
    const parsedTax = Number(taxAmount || '0');
    if (Number.isNaN(parsedDiscount) || parsedDiscount < 0) {
      setActionError('Discount amount cannot be negative.');
      return;
    }
    if (Number.isNaN(parsedTax) || parsedTax < 0) {
      setActionError('Tax amount cannot be negative.');
      return;
    }

    setIsGeneratingInvoice(true);
    try {
      const res = await garageService.generateInvoice(jobCard.id, {
        discountAmount: parsedDiscount,
        taxAmount: parsedTax,
      });
      if (!res.success || !res.data) throw new Error(res.message || 'Invoice generation failed.');
      hydrateFromJobCard(res.data);
      success('Invoice generated', `Invoice ${res.data.invoiceNumber} created.`);
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Failed to generate invoice.';
      setActionError(msg);
      toastError('Invoice failed', msg);
    } finally {
      setIsGeneratingInvoice(false);
    }
  };

  const handleRecordPayment = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!jobCard || isRecordingPayment) return;
    setActionError(null);

    const amt = Number(paymentAmount);
    if (Number.isNaN(amt) || amt <= 0) {
      setActionError('Payment amount must be greater than zero.');
      return;
    }
    if (amt > jobCard.balanceAmount) {
      setActionError(`Payment amount cannot exceed outstanding balance (${formatMoney(jobCard.balanceAmount)}).`);
      return;
    }

    setIsRecordingPayment(true);
    try {
      const res = await garageService.recordPayment(jobCard.id, {
        amount: amt,
        method: paymentMethod,
        reference: paymentReference.trim() || null,
      });
      if (!res.success || !res.data) throw new Error(res.message || 'Payment failed.');
      setPaymentReference('');
      hydrateFromJobCard(res.data);
      success('Payment recorded', `Recorded ${formatMoney(amt)}.`);
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Failed to record payment.';
      setActionError(msg);
      toastError('Payment failed', msg);
    } finally {
      setIsRecordingPayment(false);
    }
  };

  if (isLoading) {
    return (
      <div role="status" className="py-16 flex flex-col items-center justify-center gap-3 text-slate-500">
        <Loader2 className="w-6 h-6 animate-spin text-blue-600" />
        <span className="text-sm font-medium">Loading job card...</span>
      </div>
    );
  }

  if (loadError || !jobCard) {
    return (
      <ErrorState
        title="Unable to load job card"
        message={loadError ?? 'Job card not found.'}
        onRetry={() => void loadJobCard()}
      />
    );
  }

  const statusMeta = JOB_CARD_STATUS_META[jobCard.status];
  const allowedTransitions = ALLOWED_STATUS_TRANSITIONS[jobCard.status] ?? [];
  const isLockedForItemEdits =
    jobCard.status === GarageJobCardStatus.Delivered ||
    jobCard.status === GarageJobCardStatus.Cancelled ||
    Boolean(jobCard.invoicedAtUtc);

  return (
    <div className="space-y-6">
      {/* Top Bar */}
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 print:hidden">
        <div className="space-y-1">
          <Button
            size="sm"
            variant="ghost"
            leftIcon={<ArrowLeft className="w-4 h-4" />}
            onClick={() => navigate('/garage')}
          >
            Back to Job Cards
          </Button>
          <div className="flex flex-wrap items-center gap-2.5">
            <h1 className="text-2xl font-bold font-mono text-slate-900 dark:text-slate-100 flex items-center gap-2">
              <Wrench className="w-5 h-5 text-blue-600" />
              {jobCard.jobNumber}
            </h1>
            <Badge variant={statusMeta.variant} dot>
              {statusMeta.label}
            </Badge>
            {jobCard.invoiceNumber && (
              <Badge variant="brand">{jobCard.invoiceNumber}</Badge>
            )}
          </div>
        </div>

        {jobCard.invoiceNumber && (
          <Button
            variant="outline"
            leftIcon={<Printer className="w-4 h-4" />}
            onClick={() => window.print()}
          >
            Print Invoice
          </Button>
        )}
      </div>

      {actionError && (
        <div
          role="alert"
          className="p-3.5 rounded-xl bg-rose-50 dark:bg-rose-950/30 border border-rose-200 dark:border-rose-900/50 flex items-start gap-2.5 text-xs text-rose-700 dark:text-rose-300 print:hidden"
        >
          <AlertCircle className="w-4 h-4 shrink-0 mt-0.5" />
          <span>{actionError}</span>
        </div>
      )}

      {/* Summary & Printable Invoice Header */}
      <Card className="bg-white dark:bg-slate-900 border-slate-200/90 dark:border-slate-800">
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4 text-xs">
          <div>
            <p className="text-slate-400 uppercase font-semibold">Customer</p>
            <p className="text-sm font-bold text-slate-900 dark:text-slate-100 mt-0.5">
              {jobCard.customerName}
            </p>
            <p className="text-slate-500">{jobCard.customerPhone}</p>
          </div>
          <div>
            <p className="text-slate-400 uppercase font-semibold">Vehicle</p>
            <p className="text-sm font-bold font-mono text-slate-900 dark:text-slate-100 mt-0.5">
              {jobCard.vehicleRegistrationNumber}
            </p>
            <p className="text-slate-500">{jobCard.vehicleDisplay}</p>
          </div>
          <div>
            <p className="text-slate-400 uppercase font-semibold">Branch &amp; Technician</p>
            <p className="text-sm font-semibold text-slate-900 dark:text-slate-100 mt-0.5">
              {jobCard.branchName}
            </p>
            <p className="text-slate-500">{jobCard.technicianName || 'Unassigned'}</p>
          </div>
          <div>
            <p className="text-slate-400 uppercase font-semibold">Financial Summary</p>
            <p className="text-sm font-bold text-slate-900 dark:text-slate-100 mt-0.5">
              Grand Total: {formatMoney(jobCard.grandTotal)}
            </p>
            <p className="text-slate-500">
              Paid: {formatMoney(jobCard.paidAmount)} • Balance: {formatMoney(jobCard.balanceAmount)}
            </p>
          </div>
        </div>
      </Card>

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        {/* Left 2 Columns: Details, Line Items, Billing Totals */}
        <div className="lg:col-span-2 space-y-6">
          <Card
            title="Job Details & Line Items"
            description={
              isLockedForItemEdits
                ? 'Line items are locked because the job card is invoiced, delivered, or cancelled.'
                : 'Update diagnosis, technician, and labour/parts line items.'
            }
          >
            <form onSubmit={handleSaveDetails} className="space-y-4" noValidate>
              <Input
                label="Complaint"
                value={complaint}
                disabled={isLockedForItemEdits}
                onChange={(e) => setComplaint(e.target.value)}
                required
              />
              <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
                <Input
                  label="Diagnosis"
                  value={diagnosis}
                  disabled={isLockedForItemEdits}
                  onChange={(e) => setDiagnosis(e.target.value)}
                />
                <Input
                  label="Technician"
                  value={technicianName}
                  disabled={isLockedForItemEdits}
                  onChange={(e) => setTechnicianName(e.target.value)}
                />
                <Input
                  label="Expected Delivery"
                  type="datetime-local"
                  value={expectedDelivery}
                  disabled={isLockedForItemEdits}
                  onChange={(e) => setExpectedDelivery(e.target.value)}
                />
              </div>

              <div className="space-y-2.5 pt-2 border-t border-slate-100 dark:border-slate-800">
                <div className="flex items-center justify-between">
                  <span className="text-xs font-semibold uppercase tracking-wider text-slate-400">
                    Labour &amp; Parts ({jobCard.items.length})
                  </span>
                  {!isLockedForItemEdits && (
                    <Button
                      type="button"
                      size="sm"
                      variant="outline"
                      leftIcon={<Plus className="w-3.5 h-3.5" />}
                      onClick={() =>
                        setItems((prev) => [
                          ...prev,
                          { itemType: GarageJobCardItemType.Labour, description: '', quantity: 1, unitPrice: 0 },
                        ])
                      }
                    >
                      Add Item
                    </Button>
                  )}
                </div>

                {isLockedForItemEdits ? (
                  <div className="divide-y divide-slate-100 dark:divide-slate-800 text-xs">
                    {jobCard.items.length === 0 ? (
                      <p className="text-slate-500 py-2">No line items recorded.</p>
                    ) : (
                      jobCard.items.map((item) => (
                        <div key={item.id} className="py-2 flex items-center justify-between gap-4">
                          <div>
                            <Badge variant="neutral" size="sm">
                              {ITEM_TYPE_LABELS[item.itemType]}
                            </Badge>{' '}
                            <span className="font-medium text-slate-900 dark:text-slate-100">
                              {item.description}
                            </span>
                          </div>
                          <div className="text-right font-mono">
                            {item.quantity} × {formatMoney(item.unitPrice)} ={' '}
                            <strong>{formatMoney(item.lineTotal)}</strong>
                          </div>
                        </div>
                      ))
                    )}
                  </div>
                ) : (
                  items.map((item, idx) => (
                    <div key={idx} className="grid grid-cols-1 sm:grid-cols-12 gap-2 items-end">
                      <div className="sm:col-span-3">
                        <Select
                          label="Type"
                          value={String(item.itemType)}
                          onChange={(e) =>
                            setItems((prev) =>
                              prev.map((row, rIdx) =>
                                rIdx === idx
                                  ? { ...row, itemType: Number(e.target.value) as GarageJobCardItemType }
                                  : row
                              )
                            )
                          }
                          options={[
                            { value: String(GarageJobCardItemType.Labour), label: 'Labour' },
                            { value: String(GarageJobCardItemType.Part), label: 'Spare Part' },
                          ]}
                        />
                      </div>
                      <div className="sm:col-span-4">
                        <Input
                          label="Description"
                          value={item.description}
                          onChange={(e) =>
                            setItems((prev) =>
                              prev.map((row, rIdx) =>
                                rIdx === idx ? { ...row, description: e.target.value } : row
                              )
                            )
                          }
                          required
                        />
                      </div>
                      <div className="sm:col-span-2">
                        <Input
                          label="Qty"
                          type="number"
                          step="0.01"
                          value={String(item.quantity)}
                          onChange={(e) =>
                            setItems((prev) =>
                              prev.map((row, rIdx) =>
                                rIdx === idx ? { ...row, quantity: Number(e.target.value) } : row
                              )
                            )
                          }
                          required
                        />
                      </div>
                      <div className="sm:col-span-2">
                        <Input
                          label="Unit Price"
                          type="number"
                          step="0.01"
                          value={String(item.unitPrice)}
                          onChange={(e) =>
                            setItems((prev) =>
                              prev.map((row, rIdx) =>
                                rIdx === idx ? { ...row, unitPrice: Number(e.target.value) } : row
                              )
                            )
                          }
                          required
                        />
                      </div>
                      <div className="sm:col-span-1 flex justify-end">
                        <Button
                          type="button"
                          size="sm"
                          variant="ghost"
                          aria-label={`Remove item ${idx + 1}`}
                          onClick={() => setItems((prev) => prev.filter((_, rIdx) => rIdx !== idx))}
                        >
                          <Trash2 className="w-4 h-4 text-rose-500" />
                        </Button>
                      </div>
                    </div>
                  ))
                )}
              </div>

              {!isLockedForItemEdits && (
                <div className="flex justify-end print:hidden">
                  <Button
                    type="submit"
                    variant="primary"
                    isLoading={isSavingDetails}
                    leftIcon={<Save className="w-4 h-4" />}
                  >
                    Save Job Details
                  </Button>
                </div>
              )}
            </form>
          </Card>

          {/* Authoritative Backend Totals & Invoice */}
          <Card title="Billing & Invoice" description="Authoritative totals calculated by the backend.">
            <div className="grid grid-cols-2 sm:grid-cols-5 gap-3 text-xs pb-4 border-b border-slate-100 dark:border-slate-800">
              <div>
                <p className="text-slate-400">Labour</p>
                <p className="font-bold text-sm text-slate-900 dark:text-slate-100">
                  {formatMoney(jobCard.labourTotal)}
                </p>
              </div>
              <div>
                <p className="text-slate-400">Parts</p>
                <p className="font-bold text-sm text-slate-900 dark:text-slate-100">
                  {formatMoney(jobCard.partsTotal)}
                </p>
              </div>
              <div>
                <p className="text-slate-400">Discount</p>
                <p className="font-bold text-sm text-slate-900 dark:text-slate-100">
                  {formatMoney(jobCard.discountAmount)}
                </p>
              </div>
              <div>
                <p className="text-slate-400">Tax</p>
                <p className="font-bold text-sm text-slate-900 dark:text-slate-100">
                  {formatMoney(jobCard.taxAmount)}
                </p>
              </div>
              <div>
                <p className="text-slate-400">Grand Total</p>
                <p className="font-bold text-sm text-blue-600 dark:text-blue-400">
                  {formatMoney(jobCard.grandTotal)}
                </p>
              </div>
            </div>

            {jobCard.invoiceNumber ? (
              <div className="pt-4 flex flex-col sm:flex-row sm:items-center justify-between gap-2 text-xs">
                <div>
                  <span className="font-semibold text-slate-900 dark:text-slate-100">
                    Invoice: <span className="font-mono">{jobCard.invoiceNumber}</span>
                  </span>
                  <span className="text-slate-500 ml-2">
                    Issued {formatUtcDate(jobCard.invoicedAtUtc)}
                  </span>
                </div>
                <div className="font-semibold">
                  Paid: {formatMoney(jobCard.paidAmount)} • Balance: {formatMoney(jobCard.balanceAmount)}
                </div>
              </div>
            ) : jobCard.status === GarageJobCardStatus.Cancelled ? (
              <p className="pt-4 text-xs text-slate-500">
                Cannot generate an invoice for a cancelled job card.
              </p>
            ) : (
              <form onSubmit={handleGenerateInvoice} className="pt-4 grid grid-cols-1 sm:grid-cols-3 gap-3 items-end print:hidden" noValidate>
                <Input
                  label="Discount Amount"
                  type="number"
                  step="0.01"
                  value={discountAmount}
                  onChange={(e) => setDiscountAmount(e.target.value)}
                />
                <Input
                  label="Tax Amount"
                  type="number"
                  step="0.01"
                  value={taxAmount}
                  onChange={(e) => setTaxAmount(e.target.value)}
                />
                <Button
                  type="submit"
                  variant="primary"
                  isLoading={isGeneratingInvoice}
                  leftIcon={<FileText className="w-4 h-4" />}
                >
                  Generate Invoice
                </Button>
              </form>
            )}
          </Card>
        </div>

        {/* Right Column: Status Transitions, Timeline, Payments */}
        <div className="space-y-6 print:hidden">
          <Card title="Service Status" description="Transition status and view history.">
            {allowedTransitions.length > 0 ? (
              <form onSubmit={handleTransitionStatus} className="space-y-3 pb-4 border-b border-slate-100 dark:border-slate-800">
                <Select
                  label="Next Status"
                  value={nextStatus}
                  onChange={(e) => setNextStatus(e.target.value)}
                  options={allowedTransitions.map((st) => ({
                    value: String(st),
                    label: JOB_CARD_STATUS_META[st].label,
                  }))}
                />
                <Input
                  label="Status Note"
                  value={statusNote}
                  onChange={(e) => setStatusNote(e.target.value)}
                  placeholder="Optional transition note"
                />
                <Button type="submit" variant="primary" fullWidth isLoading={isUpdatingStatus}>
                  Update Status
                </Button>
              </form>
            ) : (
              <p className="text-xs text-slate-500 pb-3 border-b border-slate-100 dark:border-slate-800">
                No further status transitions available from <strong>{statusMeta.label}</strong>.
              </p>
            )}

            <div className="pt-4 space-y-2.5">
              <h3 className="text-xs font-semibold uppercase tracking-wider text-slate-400 flex items-center gap-1.5">
                <Clock className="w-3.5 h-3.5" /> Status History
              </h3>
              <ul className="space-y-2 text-xs">
                {jobCard.statusHistory.map((h) => (
                  <li key={h.id} className="p-2.5 rounded-lg bg-slate-50 dark:bg-slate-800/50">
                    <div className="font-semibold text-slate-800 dark:text-slate-200">
                      {h.fromStatus ? `${JOB_CARD_STATUS_META[h.fromStatus].label} → ` : ''}
                      {JOB_CARD_STATUS_META[h.toStatus].label}
                    </div>
                    {h.note && <p className="text-slate-500 mt-0.5">{h.note}</p>}
                    <p className="text-[11px] text-slate-400 mt-0.5">{formatUtcDate(h.changedAtUtc)}</p>
                  </li>
                ))}
              </ul>
            </div>
          </Card>

          <Card title="Payments" description={`Balance: ${formatMoney(jobCard.balanceAmount)}`}>
            {jobCard.invoiceNumber && jobCard.balanceAmount > 0 && jobCard.status !== GarageJobCardStatus.Cancelled ? (
              <form onSubmit={handleRecordPayment} className="space-y-3 pb-4 border-b border-slate-100 dark:border-slate-800" noValidate>
                <Input
                  label="Payment Amount"
                  type="number"
                  step="0.01"
                  value={paymentAmount}
                  onChange={(e) => setPaymentAmount(e.target.value)}
                  required
                />
                <Select
                  label="Payment Method"
                  value={String(paymentMethod)}
                  onChange={(e) => setPaymentMethod(Number(e.target.value) as GaragePaymentMethod)}
                  options={[
                    { value: String(GaragePaymentMethod.Cash), label: 'Cash' },
                    { value: String(GaragePaymentMethod.UPI), label: 'UPI' },
                    { value: String(GaragePaymentMethod.Card), label: 'Card' },
                    { value: String(GaragePaymentMethod.BankTransfer), label: 'Bank Transfer' },
                  ]}
                />
                <Input
                  label="Reference"
                  value={paymentReference}
                  onChange={(e) => setPaymentReference(e.target.value)}
                  placeholder="Optional UTR / receipt #"
                />
                <Button
                  type="submit"
                  variant="primary"
                  fullWidth
                  isLoading={isRecordingPayment}
                  leftIcon={<CreditCard className="w-4 h-4" />}
                >
                  Record Payment
                </Button>
              </form>
            ) : (
              <p className="text-xs text-slate-500 pb-3 border-b border-slate-100 dark:border-slate-800">
                {!jobCard.invoiceNumber
                  ? 'Generate an invoice before recording payments.'
                  : 'Balance is fully settled.'}
              </p>
            )}

            <div className="pt-4 space-y-2">
              <h3 className="text-xs font-semibold uppercase tracking-wider text-slate-400">
                Payment History
              </h3>
              {jobCard.payments.length === 0 ? (
                <p className="text-xs text-slate-500">No payments recorded yet.</p>
              ) : (
                <ul className="space-y-2 text-xs">
                  {jobCard.payments.map((p) => (
                    <li
                      key={p.id}
                      className="p-2.5 rounded-lg bg-slate-50 dark:bg-slate-800/50 flex items-center justify-between gap-2"
                    >
                      <div>
                        <p className="font-semibold text-slate-800 dark:text-slate-200">
                          {PAYMENT_METHOD_LABELS[p.method]}
                        </p>
                        {p.reference && <p className="text-slate-500">{p.reference}</p>}
                        <p className="text-[11px] text-slate-400">{formatUtcDate(p.paidAtUtc)}</p>
                      </div>
                      <span className="font-bold text-emerald-600 dark:text-emerald-400">
                        {formatMoney(p.amount)}
                      </span>
                    </li>
                  ))}
                </ul>
              )}
            </div>
          </Card>
        </div>
      </div>
    </div>
  );
};

export default GarageJobCardDetailPage;
