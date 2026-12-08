import React, { useCallback, useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  Wrench,
  Plus,
  Search,
  Trash2,
  AlertCircle,
  Loader2,
  ArrowRight,
  Car,
  User,
} from 'lucide-react';
import { Button } from '../components/common/Button';
import { Input } from '../components/common/Input';
import { Select } from '../components/common/Select';
import { Card } from '../components/common/Card';
import { Modal } from '../components/common/Modal';
import { Badge } from '../components/common/Badge';
import { Pagination } from '../components/common/Pagination';
import { EmptyState } from '../components/feedback/EmptyState';
import { ErrorState } from '../components/feedback/ErrorState';
import { garageService } from '../api/services/garageService';
import { useToast } from '../context/ToastContext';
import {
  GarageJobCardItemType,
  GarageJobCardStatus,
  type GarageBranchDto,
  type GarageCustomerDto,
  type GarageJobCardItemInput,
  type GarageJobCardSummaryDto,
  type GarageVehicleDto,
} from '../api/types/garage';
import { JOB_CARD_STATUS_META, formatMoney, formatUtcDate, toUtcIsoOrNull } from '../utils/garageHelpers';

const statusFilterOptions: Array<{ value: '' | GarageJobCardStatus; label: string }> = [
  { value: '', label: 'All' },
  { value: GarageJobCardStatus.Open, label: 'Open' },
  { value: GarageJobCardStatus.InProgress, label: 'In Progress' },
  { value: GarageJobCardStatus.WaitingForParts, label: 'Waiting for Parts' },
  { value: GarageJobCardStatus.Completed, label: 'Completed' },
  { value: GarageJobCardStatus.Delivered, label: 'Delivered' },
  { value: GarageJobCardStatus.Cancelled, label: 'Cancelled' },
];

export const GarageJobCardsPage: React.FC = () => {
  const navigate = useNavigate();
  const { success, error: toastError } = useToast();

  const [jobCards, setJobCards] = useState<GarageJobCardSummaryDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const pageSize = 10;
  const [statusFilter, setStatusFilter] = useState<'' | GarageJobCardStatus>('');
  const [searchInput, setSearchInput] = useState('');
  const [searchQuery, setSearchQuery] = useState('');
  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  // Create Job Card Modal state
  const [createOpen, setCreateOpen] = useState(false);
  const [branches, setBranches] = useState<GarageBranchDto[]>([]);
  const [customers, setCustomers] = useState<GarageCustomerDto[]>([]);
  const [vehicles, setVehicles] = useState<GarageVehicleDto[]>([]);
  const [isLoadingRefs, setIsLoadingRefs] = useState(false);
  const [isLoadingVehicles, setIsLoadingVehicles] = useState(false);

  const [branchId, setBranchId] = useState('');
  const [customerId, setCustomerId] = useState('');
  const [vehicleId, setVehicleId] = useState('');
  const [complaint, setComplaint] = useState('');
  const [diagnosis, setDiagnosis] = useState('');
  const [technicianName, setTechnicianName] = useState('');
  const [expectedDelivery, setExpectedDelivery] = useState('');
  const [items, setItems] = useState<GarageJobCardItemInput[]>([]);
  const [formError, setFormError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const loadJobCards = useCallback(
    async (
      targetPage: number,
      status: '' | GarageJobCardStatus,
      query: string,
      signal?: AbortSignal
    ) => {
      setIsLoading(true);
      setLoadError(null);
      try {
        const res = await garageService.getJobCards(
          { status, search: query, page: targetPage, pageSize },
          signal
        );
        if (!res.success || !res.data) {
          throw new Error(res.message || 'Unable to load job cards.');
        }
        setJobCards(res.data.items);
        setTotalCount(res.data.totalCount);
      } catch (err: unknown) {
        if ((err as { isCanceled?: boolean })?.isCanceled) return;
        setLoadError(err instanceof Error ? err.message : 'Failed to load job cards.');
      } finally {
        setIsLoading(false);
      }
    },
    []
  );

  useEffect(() => {
    const controller = new AbortController();
    void loadJobCards(page, statusFilter, searchQuery, controller.signal);
    return () => controller.abort();
  }, [page, statusFilter, searchQuery, loadJobCards]);

  const openCreateModal = async () => {
    setFormError(null);
    setBranchId('');
    setCustomerId('');
    setVehicleId('');
    setVehicles([]);
    setComplaint('');
    setDiagnosis('');
    setTechnicianName('');
    setExpectedDelivery('');
    setItems([]);
    setCreateOpen(true);

    setIsLoadingRefs(true);
    try {
      const [branchRes, custRes] = await Promise.all([
        garageService.getBranches(),
        garageService.getCustomers({ page: 1, pageSize: 100 }),
      ]);
      if (!branchRes.success || !branchRes.data) {
        throw new Error(branchRes.message || 'Failed to load branches.');
      }
      setBranches(branchRes.data);
      const main = branchRes.data.find((b) => b.isMainBranch) ?? branchRes.data[0];
      if (main) setBranchId(main.id);

      if (!custRes.success || !custRes.data) {
        throw new Error(custRes.message || 'Failed to load customers.');
      }
      setCustomers(custRes.data.items);
    } catch (err: unknown) {
      setFormError(err instanceof Error ? err.message : 'Failed to load branches or customers.');
    } finally {
      setIsLoadingRefs(false);
    }
  };

  const handleCustomerChange = async (selectedCustomerId: string) => {
    setCustomerId(selectedCustomerId);
    setVehicleId('');
    setVehicles([]);
    if (!selectedCustomerId) return;

    setIsLoadingVehicles(true);
    try {
      const res = await garageService.getCustomerVehicles(selectedCustomerId);
      if (!res.success || !res.data) {
        throw new Error(res.message || 'Failed to load customer vehicles.');
      }
      setVehicles(res.data);
      if (res.data.length === 1) {
        setVehicleId(res.data[0].id);
      }
    } catch (err: unknown) {
      setFormError(err instanceof Error ? err.message : 'Failed to load customer vehicles.');
    } finally {
      setIsLoadingVehicles(false);
    }
  };

  const addLineItem = () => {
    setItems((prev) => [
      ...prev,
      {
        itemType: GarageJobCardItemType.Labour,
        description: '',
        quantity: 1,
        unitPrice: 0,
      },
    ]);
  };

  const updateLineItem = (index: number, patch: Partial<GarageJobCardItemInput>) => {
    setItems((prev) => prev.map((item, idx) => (idx === index ? { ...item, ...patch } : item)));
  };

  const removeLineItem = (index: number) => {
    setItems((prev) => prev.filter((_, idx) => idx !== index));
  };

  const handleCreateJobCard = async (e: React.FormEvent) => {
    e.preventDefault();
    if (isSubmitting) return;
    setFormError(null);

    if (!customerId) {
      setFormError('Please select a customer.');
      return;
    }
    if (!vehicleId) {
      setFormError('Please select a vehicle.');
      return;
    }
    if (!complaint.trim()) {
      setFormError('Customer complaint is required.');
      return;
    }

    for (const item of items) {
      if (!item.description.trim() || item.quantity <= 0 || item.unitPrice < 0) {
        setFormError('Each line item requires a description, quantity > 0, and unit price >= 0.');
        return;
      }
    }

    setIsSubmitting(true);
    try {
      const res = await garageService.createJobCard({
        branchId: branchId || null,
        customerId,
        vehicleId,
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

      if (!res.success || !res.data) {
        throw new Error(res.message || 'Failed to create job card.');
      }

      success('Job card created', `Opened ${res.data.jobNumber}.`);
      setCreateOpen(false);
      navigate(`/garage/job-cards/${res.data.id}`);
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Unable to create job card.';
      setFormError(msg);
      toastError('Creation failed', msg);
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleSearchSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    setPage(1);
    setSearchQuery(searchInput.trim());
  };

  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));

  return (
    <div className="space-y-6">
      {/* Header */}
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold tracking-tight text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
            <Wrench className="w-6 h-6 text-blue-600" />
            Garage Job Cards
          </h1>
          <p className="text-sm text-slate-500 dark:text-slate-400 mt-1">
            Create job cards, track service progress, generate invoices, and record payments.
          </p>
        </div>

        <Button
          variant="primary"
          leftIcon={<Plus className="w-4 h-4" />}
          onClick={() => void openCreateModal()}
        >
          New Job Card
        </Button>
      </div>

      {/* Filters */}
      <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-3">
        <div className="flex flex-wrap gap-1.5" role="group" aria-label="Filter by status">
          {statusFilterOptions.map((opt) => {
            const active = statusFilter === opt.value;
            return (
              <button
                key={String(opt.value)}
                type="button"
                aria-pressed={active}
                onClick={() => {
                  setStatusFilter(opt.value);
                  setPage(1);
                }}
                className={`px-3 py-1.5 rounded-full text-xs font-medium border transition-colors cursor-pointer ${
                  active
                    ? 'bg-blue-600 text-white border-blue-600'
                    : 'bg-white dark:bg-slate-900 text-slate-600 dark:text-slate-300 border-slate-200 dark:border-slate-700 hover:border-blue-300'
                }`}
              >
                {opt.label}
              </button>
            );
          })}
        </div>

        <form onSubmit={handleSearchSubmit} className="flex gap-2 w-full lg:w-80">
          <Input
            placeholder="Search job #, reg #, customer..."
            aria-label="Search job cards"
            value={searchInput}
            onChange={(e) => setSearchInput(e.target.value)}
            leftIcon={<Search className="w-4 h-4" />}
          />
          <Button type="submit" variant="outline">
            Search
          </Button>
        </form>
      </div>

      {/* Job Cards List */}
      {loadError ? (
        <ErrorState
          title="Unable to load job cards"
          message={loadError}
          onRetry={() => void loadJobCards(page, statusFilter, searchQuery)}
        />
      ) : isLoading && jobCards.length === 0 ? (
        <Card className="bg-white dark:bg-slate-900 border-slate-200/90 dark:border-slate-800">
          <div role="status" className="py-12 flex flex-col items-center justify-center gap-3 text-slate-500">
            <Loader2 className="w-6 h-6 animate-spin text-blue-600" />
            <span className="text-sm font-medium">Loading job cards...</span>
          </div>
        </Card>
      ) : jobCards.length === 0 ? (
        <EmptyState
          icon={<Wrench className="w-6 h-6" />}
          title="No job cards found"
          description={
            searchQuery || statusFilter !== ''
              ? 'Try clearing your search or status filters.'
              : 'Create your first garage job card to start tracking repairs and billing.'
          }
          actionLabel="New Job Card"
          onAction={() => void openCreateModal()}
        />
      ) : (
        <div className="space-y-3">
          {jobCards.map((jc) => {
            const meta = JOB_CARD_STATUS_META[jc.status];
            return (
              <Card
                key={jc.id}
                className="bg-white dark:bg-slate-900 border-slate-200/90 dark:border-slate-800 hover:border-blue-300 transition-colors"
              >
                <div className="flex flex-col md:flex-row md:items-center justify-between gap-4">
                  <div className="space-y-1.5 min-w-0">
                    <div className="flex flex-wrap items-center gap-2">
                      <span className="font-mono text-sm font-bold text-slate-900 dark:text-slate-100">
                        {jc.jobNumber}
                      </span>
                      <Badge variant={meta.variant} dot>
                        {meta.label}
                      </Badge>
                      {jc.invoiceNumber && (
                        <Badge variant="neutral" size="sm">
                          {jc.invoiceNumber}
                        </Badge>
                      )}
                    </div>

                    <p className="text-sm text-slate-700 dark:text-slate-200 font-medium">
                      {jc.complaint}
                    </p>

                    <div className="flex flex-wrap items-center gap-x-4 gap-y-1 text-xs text-slate-500 dark:text-slate-400">
                      <span className="inline-flex items-center gap-1">
                        <User className="w-3.5 h-3.5" /> {jc.customerName} ({jc.customerPhone})
                      </span>
                      <span className="inline-flex items-center gap-1 font-mono">
                        <Car className="w-3.5 h-3.5" /> {jc.vehicleRegistrationNumber} — {jc.vehicleDisplay}
                      </span>
                      <span>Branch: {jc.branchName}</span>
                      <span>Opened: {formatUtcDate(jc.createdAtUtc)}</span>
                    </div>
                  </div>

                  <div className="flex items-center justify-between md:justify-end gap-4 shrink-0">
                    <div className="text-right text-xs">
                      <p className="font-bold text-sm text-slate-900 dark:text-slate-100">
                        Total: {formatMoney(jc.grandTotal)}
                      </p>
                      <p className="text-slate-500 dark:text-slate-400">
                        Balance: {formatMoney(jc.balanceAmount)}
                      </p>
                    </div>
                    <Button
                      size="sm"
                      variant="outline"
                      rightIcon={<ArrowRight className="w-3.5 h-3.5" />}
                      onClick={() => navigate(`/garage/job-cards/${jc.id}`)}
                    >
                      Open
                    </Button>
                  </div>
                </div>
              </Card>
            );
          })}

          <Pagination
            currentPage={page}
            totalPages={totalPages}
            totalItems={totalCount}
            pageSize={pageSize}
            onPageChange={setPage}
          />
        </div>
      )}

      {/* Create Job Card Modal */}
      <Modal
        isOpen={createOpen}
        onClose={() => !isSubmitting && setCreateOpen(false)}
        title="Create Job Card"
        description="Open a new service job card scoped to your active organization."
        size="xl"
      >
        <form onSubmit={handleCreateJobCard} className="space-y-4" noValidate>
          {formError && (
            <div
              role="alert"
              className="p-3 rounded-xl bg-rose-50 dark:bg-rose-950/30 border border-rose-200 dark:border-rose-900/50 flex items-start gap-2 text-xs text-rose-700 dark:text-rose-300"
            >
              <AlertCircle className="w-4 h-4 shrink-0 mt-0.5" />
              <span>{formError}</span>
            </div>
          )}

          {isLoadingRefs ? (
            <div role="status" className="py-6 flex items-center justify-center gap-2 text-xs text-slate-500">
              <Loader2 className="w-4 h-4 animate-spin text-blue-600" />
              <span>Loading branches and customers...</span>
            </div>
          ) : (
            <>
              <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
                <Select
                  label="Branch"
                  value={branchId}
                  onChange={(e) => setBranchId(e.target.value)}
                  options={branches.map((b) => ({
                    value: b.id,
                    label: `${b.name} (${b.branchCode})`,
                  }))}
                  required
                />

                <Select
                  label="Customer"
                  value={customerId}
                  onChange={(e) => void handleCustomerChange(e.target.value)}
                  options={[
                    { value: '', label: 'Select customer...' },
                    ...customers.map((c) => ({
                      value: c.id,
                      label: `${c.name} (${c.phone})`,
                    })),
                  ]}
                  required
                />

                <Select
                  label="Vehicle"
                  value={vehicleId}
                  disabled={!customerId || isLoadingVehicles}
                  onChange={(e) => setVehicleId(e.target.value)}
                  options={[
                    {
                      value: '',
                      label: isLoadingVehicles
                        ? 'Loading vehicles...'
                        : vehicles.length === 0 && customerId
                          ? 'No vehicles registered'
                          : 'Select vehicle...',
                    },
                    ...vehicles.map((v) => ({
                      value: v.id,
                      label: `${v.registrationNumber} — ${v.make} ${v.model}`,
                    })),
                  ]}
                  required
                />
              </div>

              <Input
                label="Customer Complaint"
                value={complaint}
                onChange={(e) => setComplaint(e.target.value)}
                placeholder="Describe reported issue or requested service..."
                required
              />

              <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
                <Input
                  label="Initial Diagnosis"
                  value={diagnosis}
                  onChange={(e) => setDiagnosis(e.target.value)}
                  placeholder="Optional inspection notes"
                />
                <Input
                  label="Assigned Technician"
                  value={technicianName}
                  onChange={(e) => setTechnicianName(e.target.value)}
                  placeholder="Technician name"
                />
                <Input
                  label="Expected Delivery"
                  type="datetime-local"
                  value={expectedDelivery}
                  onChange={(e) => setExpectedDelivery(e.target.value)}
                />
              </div>

              {/* Line Items */}
              <div className="space-y-2.5 pt-2 border-t border-slate-100 dark:border-slate-800">
                <div className="flex items-center justify-between">
                  <span className="text-xs font-semibold uppercase tracking-wider text-slate-400">
                    Labour &amp; Spare Parts Items
                  </span>
                  <Button
                    type="button"
                    size="sm"
                    variant="outline"
                    leftIcon={<Plus className="w-3.5 h-3.5" />}
                    onClick={addLineItem}
                  >
                    Add Line Item
                  </Button>
                </div>

                {items.map((item, idx) => (
                  <div key={idx} className="grid grid-cols-1 sm:grid-cols-12 gap-2 items-end">
                    <div className="sm:col-span-3">
                      <Select
                        label="Type"
                        value={String(item.itemType)}
                        onChange={(e) =>
                          updateLineItem(idx, {
                            itemType: Number(e.target.value) as GarageJobCardItemType,
                          })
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
                        onChange={(e) => updateLineItem(idx, { description: e.target.value })}
                        placeholder="Work or part name"
                        required
                      />
                    </div>
                    <div className="sm:col-span-2">
                      <Input
                        label="Qty"
                        type="number"
                        step="0.01"
                        value={String(item.quantity)}
                        onChange={(e) => updateLineItem(idx, { quantity: Number(e.target.value) })}
                        required
                      />
                    </div>
                    <div className="sm:col-span-2">
                      <Input
                        label="Unit Price"
                        type="number"
                        step="0.01"
                        value={String(item.unitPrice)}
                        onChange={(e) => updateLineItem(idx, { unitPrice: Number(e.target.value) })}
                        required
                      />
                    </div>
                    <div className="sm:col-span-1 flex justify-end">
                      <Button
                        type="button"
                        size="sm"
                        variant="ghost"
                        aria-label={`Remove line item ${idx + 1}`}
                        onClick={() => removeLineItem(idx)}
                      >
                        <Trash2 className="w-4 h-4 text-rose-500" />
                      </Button>
                    </div>
                  </div>
                ))}
              </div>
            </>
          )}

          <div className="pt-3 flex justify-end gap-2">
            <Button
              type="button"
              variant="outline"
              disabled={isSubmitting}
              onClick={() => setCreateOpen(false)}
            >
              Cancel
            </Button>
            <Button type="submit" variant="primary" isLoading={isSubmitting || isLoadingRefs}>
              Create Job Card
            </Button>
          </div>
        </form>
      </Modal>
    </div>
  );
};

export default GarageJobCardsPage;
