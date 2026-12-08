import React, { useCallback, useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  Users,
  Plus,
  Search,
  Edit2,
  Car,
  History,
  Phone,
  Mail,
  MapPin,
  AlertCircle,
  Loader2,
  Eye,
} from 'lucide-react';
import { Button } from '../components/common/Button';
import { Input } from '../components/common/Input';
import { Card } from '../components/common/Card';
import { Modal } from '../components/common/Modal';
import { Badge } from '../components/common/Badge';
import { Pagination } from '../components/common/Pagination';
import { EmptyState } from '../components/feedback/EmptyState';
import { ErrorState } from '../components/feedback/ErrorState';
import { garageService } from '../api/services/garageService';
import { useToast } from '../context/ToastContext';
import type {
  GarageCustomerDto,
  GarageJobCardSummaryDto,
  GarageVehicleDto,
} from '../api/types/garage';
import { JOB_CARD_STATUS_META, formatMoney, formatUtcDate } from '../utils/garageHelpers';

export const CustomersPage: React.FC = () => {
  const { success, error: toastError } = useToast();
  const navigate = useNavigate();

  const [customers, setCustomers] = useState<GarageCustomerDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const pageSize = 10;
  const [searchInput, setSearchInput] = useState('');
  const [searchQuery, setSearchQuery] = useState('');
  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  // Selected customer for details drawer/panel
  const [selectedCustomer, setSelectedCustomer] = useState<GarageCustomerDto | null>(null);

  // Add/Edit Customer Modal
  const [customerModalOpen, setCustomerModalOpen] = useState(false);
  const [editingCustomer, setEditingCustomer] = useState<GarageCustomerDto | null>(null);
  const [custName, setCustName] = useState('');
  const [custPhone, setCustPhone] = useState('');
  const [custEmail, setCustEmail] = useState('');
  const [custAddress, setCustAddress] = useState('');
  const [custNotes, setCustNotes] = useState('');
  const [custFormError, setCustFormError] = useState<string | null>(null);
  const [isSavingCustomer, setIsSavingCustomer] = useState(false);

  // Add/Edit Vehicle Modal
  const [vehicleModalOpen, setVehicleModalOpen] = useState(false);
  const [vehicleCustomer, setVehicleCustomer] = useState<GarageCustomerDto | null>(null);
  const [editingVehicle, setEditingVehicle] = useState<GarageVehicleDto | null>(null);
  const [vehReg, setVehReg] = useState('');
  const [vehMake, setVehMake] = useState('');
  const [vehModel, setVehModel] = useState('');
  const [vehYear, setVehYear] = useState('');
  const [vehFuel, setVehFuel] = useState('');
  const [vehFormError, setVehFormError] = useState<string | null>(null);
  const [isSavingVehicle, setIsSavingVehicle] = useState(false);

  // Vehicle History Modal
  const [historyModalOpen, setHistoryModalOpen] = useState(false);
  const [historyVehicle, setHistoryVehicle] = useState<GarageVehicleDto | null>(null);
  const [vehicleHistory, setVehicleHistory] = useState<GarageJobCardSummaryDto[]>([]);
  const [isLoadingHistory, setIsLoadingHistory] = useState(false);
  const [historyError, setHistoryError] = useState<string | null>(null);

  const loadCustomers = useCallback(
    async (targetPage: number, query: string, signal?: AbortSignal) => {
      setIsLoading(true);
      setLoadError(null);
      try {
        const res = await garageService.getCustomers(
          { search: query, page: targetPage, pageSize },
          signal
        );
        if (!res.success || !res.data) {
          throw new Error(res.message || 'Unable to load customers.');
        }
        setCustomers(res.data.items);
        setTotalCount(res.data.totalCount);
        setSelectedCustomer((prev) => {
          if (!prev) return null;
          return res.data!.items.find((c) => c.id === prev.id) ?? prev;
        });
      } catch (err: unknown) {
        if ((err as { isCanceled?: boolean })?.isCanceled) return;
        setLoadError(err instanceof Error ? err.message : 'Failed to load customers.');
      } finally {
        setIsLoading(false);
      }
    },
    []
  );

  useEffect(() => {
    const controller = new AbortController();
    void loadCustomers(page, searchQuery, controller.signal);
    return () => controller.abort();
  }, [page, searchQuery, loadCustomers]);

  const handleSearchSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    setPage(1);
    setSearchQuery(searchInput.trim());
  };

  const openAddCustomer = () => {
    setEditingCustomer(null);
    setCustName('');
    setCustPhone('');
    setCustEmail('');
    setCustAddress('');
    setCustNotes('');
    setCustFormError(null);
    setCustomerModalOpen(true);
  };

  const openEditCustomer = (customer: GarageCustomerDto) => {
    setEditingCustomer(customer);
    setCustName(customer.name);
    setCustPhone(customer.phone);
    setCustEmail(customer.email ?? '');
    setCustAddress(customer.address ?? '');
    setCustNotes(customer.notes ?? '');
    setCustFormError(null);
    setCustomerModalOpen(true);
  };

  const handleSaveCustomer = async (e: React.FormEvent) => {
    e.preventDefault();
    if (isSavingCustomer) return;
    setCustFormError(null);

    if (!custName.trim() || !custPhone.trim()) {
      setCustFormError('Customer name and phone number are required.');
      return;
    }

    setIsSavingCustomer(true);
    try {
      const payload = {
        name: custName.trim(),
        phone: custPhone.trim(),
        email: custEmail.trim() || null,
        address: custAddress.trim() || null,
        notes: custNotes.trim() || null,
      };

      const res = editingCustomer
        ? await garageService.updateCustomer(editingCustomer.id, payload)
        : await garageService.createCustomer(payload);

      if (!res.success || !res.data) {
        throw new Error(res.message || 'Failed to save customer.');
      }

      success(
        editingCustomer ? 'Customer updated' : 'Customer created',
        `${res.data.name} saved.`
      );
      setCustomerModalOpen(false);
      setSelectedCustomer(res.data);
      await loadCustomers(page, searchQuery);
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Unable to save customer.';
      setCustFormError(msg);
      toastError('Save failed', msg);
    } finally {
      setIsSavingCustomer(false);
    }
  };

  const openAddVehicle = (customer: GarageCustomerDto) => {
    setVehicleCustomer(customer);
    setEditingVehicle(null);
    setVehReg('');
    setVehMake('');
    setVehModel('');
    setVehYear('');
    setVehFuel('');
    setVehFormError(null);
    setVehicleModalOpen(true);
  };

  const openEditVehicle = (customer: GarageCustomerDto, vehicle: GarageVehicleDto) => {
    setVehicleCustomer(customer);
    setEditingVehicle(vehicle);
    setVehReg(vehicle.registrationNumber);
    setVehMake(vehicle.make);
    setVehModel(vehicle.model);
    setVehYear(vehicle.year ? String(vehicle.year) : '');
    setVehFuel(vehicle.fuelType ?? '');
    setVehFormError(null);
    setVehicleModalOpen(true);
  };

  const handleSaveVehicle = async (e: React.FormEvent) => {
    e.preventDefault();
    if (isSavingVehicle || !vehicleCustomer) return;
    setVehFormError(null);

    if (!vehReg.trim() || !vehMake.trim() || !vehModel.trim()) {
      setVehFormError('Registration number, make, and model are required.');
      return;
    }

    const parsedYear = vehYear.trim() ? Number(vehYear.trim()) : null;
    if (
      parsedYear !== null &&
      (Number.isNaN(parsedYear) || !Number.isInteger(parsedYear) || parsedYear < 1900 || parsedYear > 2100)
    ) {
      setVehFormError('Vehicle year must be a whole number between 1900 and 2100.');
      return;
    }

    setIsSavingVehicle(true);
    try {
      const res = editingVehicle
        ? await garageService.updateVehicle(editingVehicle.id, {
            registrationNumber: vehReg.trim(),
            make: vehMake.trim(),
            model: vehModel.trim(),
            year: parsedYear,
            fuelType: vehFuel.trim() || null,
          })
        : await garageService.createVehicle({
            customerId: vehicleCustomer.id,
            registrationNumber: vehReg.trim(),
            make: vehMake.trim(),
            model: vehModel.trim(),
            year: parsedYear,
            fuelType: vehFuel.trim() || null,
          });

      if (!res.success || !res.data) {
        throw new Error(res.message || 'Failed to save vehicle.');
      }

      success(
        editingVehicle ? 'Vehicle updated' : 'Vehicle registered',
        `${res.data.registrationNumber} (${res.data.make} ${res.data.model})`
      );
      const savedVehicle = res.data;
      setSelectedCustomer((prev) => {
        if (!prev || prev.id !== vehicleCustomer.id) return prev;
        const existing = prev.vehicles ?? [];
        const updatedVehicles = editingVehicle
          ? existing.map((v) => (v.id === savedVehicle.id ? savedVehicle : v))
          : [savedVehicle, ...existing];
        return { ...prev, vehicles: updatedVehicles };
      });
      setVehicleModalOpen(false);
      await loadCustomers(page, searchQuery);
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Unable to save vehicle.';
      setVehFormError(msg);
      toastError('Save failed', msg);
    } finally {
      setIsSavingVehicle(false);
    }
  };

  const openVehicleHistory = async (vehicle: GarageVehicleDto) => {
    setHistoryVehicle(vehicle);
    setVehicleHistory([]);
    setHistoryError(null);
    setHistoryModalOpen(true);
    setIsLoadingHistory(true);
    try {
      const res = await garageService.getVehicleHistory(vehicle.id);
      if (!res.success || !res.data) {
        throw new Error(res.message || 'Unable to load vehicle service history.');
      }
      setVehicleHistory(res.data);
    } catch (err: unknown) {
      setHistoryError(err instanceof Error ? err.message : 'Failed to load service history.');
    } finally {
      setIsLoadingHistory(false);
    }
  };

  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));

  return (
    <div className="space-y-6">
      {/* Header */}
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold tracking-tight text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
            <Users className="w-6 h-6 text-blue-600" />
            Customers &amp; Vehicles
          </h1>
          <p className="text-sm text-slate-500 dark:text-slate-400 mt-1">
            Manage garage customers, registered vehicles, and vehicle service history.
          </p>
        </div>

        <Button variant="primary" leftIcon={<Plus className="w-4 h-4" />} onClick={openAddCustomer}>
          Add Customer
        </Button>
      </div>

      {/* Search */}
      <form onSubmit={handleSearchSubmit} className="flex flex-col sm:flex-row gap-2.5 max-w-lg">
        <Input
          placeholder="Search by customer name, phone, or email..."
          aria-label="Search customers"
          value={searchInput}
          onChange={(e) => setSearchInput(e.target.value)}
          leftIcon={<Search className="w-4 h-4" />}
        />
        <Button type="submit" variant="outline">
          Search
        </Button>
      </form>

      {/* Main Content */}
      {loadError ? (
        <ErrorState
          title="Unable to load customers"
          message={loadError}
          onRetry={() => void loadCustomers(page, searchQuery)}
        />
      ) : isLoading && customers.length === 0 ? (
        <Card className="bg-white dark:bg-slate-900 border-slate-200/90 dark:border-slate-800">
          <div role="status" className="py-12 flex flex-col items-center justify-center gap-3 text-slate-500">
            <Loader2 className="w-6 h-6 animate-spin text-blue-600" />
            <span className="text-sm font-medium">Loading customers...</span>
          </div>
        </Card>
      ) : customers.length === 0 ? (
        <EmptyState
          icon={<Users className="w-6 h-6" />}
          title="No customers found"
          description={
            searchQuery
              ? 'No customers match your search query. Try clearing the search filter.'
              : 'Add your first garage customer to register vehicles and open job cards.'
          }
          actionLabel="Add Customer"
          onAction={openAddCustomer}
        />
      ) : (
        <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
          {/* Customers List */}
          <div className="lg:col-span-2 space-y-3">
            {customers.map((customer) => {
              const isSelected = selectedCustomer?.id === customer.id;
              const vehicles = customer.vehicles ?? [];
              return (
                <Card
                  key={customer.id}
                  className={`bg-white dark:bg-slate-900 transition-colors ${
                    isSelected
                      ? 'border-blue-600 ring-1 ring-blue-600/20'
                      : 'border-slate-200/90 dark:border-slate-800 hover:border-blue-300'
                  }`}
                >
                  <div className="flex flex-col sm:flex-row sm:items-start justify-between gap-4">
                    <div className="space-y-1.5 min-w-0">
                      <div className="flex items-center gap-2 flex-wrap">
                        <h2 className="text-base font-semibold text-slate-900 dark:text-slate-100">
                          {customer.name}
                        </h2>
                        <Badge variant="brand" size="sm">
                          {vehicles.length} {vehicles.length === 1 ? 'Vehicle' : 'Vehicles'}
                        </Badge>
                      </div>
                      <div className="flex flex-wrap items-center gap-x-4 gap-y-1 text-xs text-slate-500 dark:text-slate-400">
                        <span className="inline-flex items-center gap-1">
                          <Phone className="w-3.5 h-3.5" /> {customer.phone}
                        </span>
                        {customer.email && (
                          <span className="inline-flex items-center gap-1">
                            <Mail className="w-3.5 h-3.5" /> {customer.email}
                          </span>
                        )}
                        {customer.address && (
                          <span className="inline-flex items-center gap-1">
                            <MapPin className="w-3.5 h-3.5" /> {customer.address}
                          </span>
                        )}
                      </div>
                    </div>

                    <div className="flex flex-wrap items-center gap-2 shrink-0">
                      <Button
                        size="sm"
                        variant="outline"
                        leftIcon={<Eye className="w-3.5 h-3.5" />}
                        onClick={() => setSelectedCustomer(customer)}
                      >
                        Details
                      </Button>
                      <Button
                        size="sm"
                        variant="outline"
                        leftIcon={<Edit2 className="w-3.5 h-3.5" />}
                        onClick={() => openEditCustomer(customer)}
                      >
                        Edit
                      </Button>
                      <Button
                        size="sm"
                        variant="primary"
                        leftIcon={<Car className="w-3.5 h-3.5" />}
                        onClick={() => openAddVehicle(customer)}
                      >
                        Add Vehicle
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

          {/* Customer & Vehicles Detail Panel */}
          <div>
            <Card
              className="bg-white dark:bg-slate-900 border-slate-200/90 dark:border-slate-800 sticky top-20"
              title={selectedCustomer ? selectedCustomer.name : 'Customer Details'}
              description={
                selectedCustomer
                  ? `Phone: ${selectedCustomer.phone}`
                  : 'Select a customer to view vehicles and service history.'
              }
              action={
                selectedCustomer ? (
                  <Button
                    size="sm"
                    variant="outline"
                    leftIcon={<Plus className="w-3.5 h-3.5" />}
                    onClick={() => openAddVehicle(selectedCustomer)}
                  >
                    Vehicle
                  </Button>
                ) : undefined
              }
            >
              {!selectedCustomer ? (
                <p className="text-xs text-slate-500 dark:text-slate-400 py-4">
                  Click <strong>Details</strong> on any customer card to inspect contact notes and registered vehicles.
                </p>
              ) : (
                <div className="space-y-4">
                  {selectedCustomer.notes && (
                    <div className="p-3 rounded-lg bg-slate-50 dark:bg-slate-800/50 text-xs text-slate-600 dark:text-slate-300">
                      <strong className="block text-slate-700 dark:text-slate-200 mb-0.5">Notes</strong>
                      {selectedCustomer.notes}
                    </div>
                  )}

                  <div className="space-y-2.5">
                    <h3 className="text-xs font-semibold uppercase tracking-wider text-slate-400">
                      Registered Vehicles
                    </h3>
                    {(selectedCustomer.vehicles ?? []).length === 0 ? (
                      <p className="text-xs text-slate-500 dark:text-slate-400">
                        No vehicles registered under this customer yet.
                      </p>
                    ) : (
                      (selectedCustomer.vehicles ?? []).map((veh) => (
                        <div
                          key={veh.id}
                          className="p-3 rounded-xl border border-slate-200 dark:border-slate-800 space-y-2"
                        >
                          <div className="flex items-start justify-between gap-2">
                            <div>
                              <p className="text-sm font-bold font-mono text-slate-900 dark:text-slate-100">
                                {veh.registrationNumber}
                              </p>
                              <p className="text-xs text-slate-500 dark:text-slate-400">
                                {veh.make} {veh.model}
                                {veh.year ? ` (${veh.year})` : ''}
                                {veh.fuelType ? ` • ${veh.fuelType}` : ''}
                              </p>
                            </div>
                          </div>
                          <div className="flex flex-wrap gap-2">
                            <Button
                              size="sm"
                              variant="outline"
                              leftIcon={<Edit2 className="w-3 h-3" />}
                              onClick={() => openEditVehicle(selectedCustomer, veh)}
                            >
                              Edit
                            </Button>
                            <Button
                              size="sm"
                              variant="outline"
                              leftIcon={<History className="w-3 h-3" />}
                              onClick={() => void openVehicleHistory(veh)}
                            >
                              Service History
                            </Button>
                          </div>
                        </div>
                      ))
                    )}
                  </div>
                </div>
              )}
            </Card>
          </div>
        </div>
      )}

      {/* Add/Edit Customer Modal */}
      <Modal
        isOpen={customerModalOpen}
        onClose={() => !isSavingCustomer && setCustomerModalOpen(false)}
        title={editingCustomer ? 'Edit Customer' : 'Add Customer'}
        description="Customer details are strictly scoped to your active organization."
      >
        <form onSubmit={handleSaveCustomer} className="space-y-4" noValidate>
          {custFormError && (
            <div
              role="alert"
              className="p-3 rounded-xl bg-rose-50 dark:bg-rose-950/30 border border-rose-200 dark:border-rose-900/50 flex items-start gap-2 text-xs text-rose-700 dark:text-rose-300"
            >
              <AlertCircle className="w-4 h-4 shrink-0 mt-0.5" />
              <span>{custFormError}</span>
            </div>
          )}

          <Input
            label="Customer Name"
            value={custName}
            onChange={(e) => setCustName(e.target.value)}
            placeholder="e.g. Rajesh Kumar"
            required
          />
          <Input
            label="Phone Number"
            value={custPhone}
            onChange={(e) => setCustPhone(e.target.value)}
            placeholder="+91-9876543210"
            required
          />
          <Input
            label="Email Address"
            type="email"
            value={custEmail}
            onChange={(e) => setCustEmail(e.target.value)}
            placeholder="customer@example.com"
          />
          <Input
            label="Address"
            value={custAddress}
            onChange={(e) => setCustAddress(e.target.value)}
            placeholder="Street, City"
          />
          <Input
            label="Notes"
            value={custNotes}
            onChange={(e) => setCustNotes(e.target.value)}
            placeholder="Optional notes"
          />

          <div className="pt-3 flex justify-end gap-2">
            <Button
              type="button"
              variant="outline"
              disabled={isSavingCustomer}
              onClick={() => setCustomerModalOpen(false)}
            >
              Cancel
            </Button>
            <Button type="submit" variant="primary" isLoading={isSavingCustomer}>
              {editingCustomer ? 'Save Changes' : 'Create Customer'}
            </Button>
          </div>
        </form>
      </Modal>

      {/* Add/Edit Vehicle Modal */}
      <Modal
        isOpen={vehicleModalOpen}
        onClose={() => !isSavingVehicle && setVehicleModalOpen(false)}
        title={editingVehicle ? 'Edit Vehicle' : 'Register Vehicle'}
        description={vehicleCustomer ? `Customer: ${vehicleCustomer.name}` : undefined}
      >
        <form onSubmit={handleSaveVehicle} className="space-y-4" noValidate>
          {vehFormError && (
            <div
              role="alert"
              className="p-3 rounded-xl bg-rose-50 dark:bg-rose-950/30 border border-rose-200 dark:border-rose-900/50 flex items-start gap-2 text-xs text-rose-700 dark:text-rose-300"
            >
              <AlertCircle className="w-4 h-4 shrink-0 mt-0.5" />
              <span>{vehFormError}</span>
            </div>
          )}

          <Input
            label="Registration Number"
            value={vehReg}
            onChange={(e) => setVehReg(e.target.value)}
            placeholder="e.g. KA-01-AB-1234"
            required
          />
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <Input
              label="Make"
              value={vehMake}
              onChange={(e) => setVehMake(e.target.value)}
              placeholder="e.g. Hyundai"
              required
            />
            <Input
              label="Model"
              value={vehModel}
              onChange={(e) => setVehModel(e.target.value)}
              placeholder="e.g. i20"
              required
            />
          </div>
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <Input
              label="Year"
              type="number"
              value={vehYear}
              onChange={(e) => setVehYear(e.target.value)}
              placeholder="2022"
            />
            <Input
              label="Fuel Type"
              value={vehFuel}
              onChange={(e) => setVehFuel(e.target.value)}
              placeholder="Petrol / Diesel / EV"
            />
          </div>

          <div className="pt-3 flex justify-end gap-2">
            <Button
              type="button"
              variant="outline"
              disabled={isSavingVehicle}
              onClick={() => setVehicleModalOpen(false)}
            >
              Cancel
            </Button>
            <Button type="submit" variant="primary" isLoading={isSavingVehicle}>
              {editingVehicle ? 'Save Vehicle' : 'Register Vehicle'}
            </Button>
          </div>
        </form>
      </Modal>

      {/* Vehicle Service History Modal */}
      <Modal
        isOpen={historyModalOpen}
        onClose={() => setHistoryModalOpen(false)}
        title={
          historyVehicle
            ? `Service History — ${historyVehicle.registrationNumber}`
            : 'Vehicle Service History'
        }
        description={
          historyVehicle ? `${historyVehicle.make} ${historyVehicle.model}` : undefined
        }
        size="lg"
      >
        {historyError ? (
          <ErrorState title="Failed to load history" message={historyError} />
        ) : isLoadingHistory ? (
          <div role="status" className="py-8 flex items-center justify-center gap-2 text-slate-500">
            <Loader2 className="w-5 h-5 animate-spin text-blue-600" />
            <span className="text-sm">Loading service history...</span>
          </div>
        ) : vehicleHistory.length === 0 ? (
          <EmptyState
            title="No service history yet"
            description="No job cards have been created for this vehicle yet."
          />
        ) : (
          <div className="space-y-3">
            {vehicleHistory.map((jc) => {
              const statusMeta = JOB_CARD_STATUS_META[jc.status];
              return (
                <div
                  key={jc.id}
                  className="p-3.5 rounded-xl border border-slate-200 dark:border-slate-800 flex flex-col sm:flex-row sm:items-center justify-between gap-3"
                >
                  <div>
                    <div className="flex items-center gap-2">
                      <span className="font-mono text-xs font-bold text-slate-900 dark:text-slate-100">
                        {jc.jobNumber}
                      </span>
                      <Badge variant={statusMeta.variant} size="sm">
                        {statusMeta.label}
                      </Badge>
                    </div>
                    <p className="text-xs text-slate-600 dark:text-slate-300 mt-1">{jc.complaint}</p>
                    <p className="text-[11px] text-slate-400 mt-0.5">
                      Opened: {formatUtcDate(jc.createdAtUtc)} • Total: {formatMoney(jc.grandTotal)}
                    </p>
                  </div>
                  <Button
                    size="sm"
                    variant="outline"
                    onClick={() => {
                      setHistoryModalOpen(false);
                      navigate(`/garage/job-cards/${jc.id}`);
                    }}
                  >
                    Open Job Card
                  </Button>
                </div>
              );
            })}
          </div>
        )}
      </Modal>
    </div>
  );
};

export default CustomersPage;
