import React, { useCallback, useEffect, useState } from 'react';
import { Calendar, Plus } from 'lucide-react';
import { Card } from '../components/common/Card';
import { Button } from '../components/common/Button';
import { Input } from '../components/common/Input';
import { Badge } from '../components/common/Badge';
import { Modal } from '../components/common/Modal';
import { ErrorState } from '../components/feedback/ErrorState';
import { useToast } from '../context/ToastContext';
import { coreSaasService, type BranchItem } from '../api/services/coreSaasService';
import { operationsService, type AppointmentBookingItem, type ServiceCatalogItem } from '../api/services/operationsService';

export const AppointmentsPage: React.FC = () => {
  const { success, error: showError } = useToast();
  const [services, setServices] = useState<ServiceCatalogItem[]>([]);
  const [bookings, setBookings] = useState<AppointmentBookingItem[]>([]);
  const [branches, setBranches] = useState<BranchItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  const [svcModal, setSvcModal] = useState(false);
  const [svcName, setSvcName] = useState('');
  const [svcCode, setSvcCode] = useState('');
  const [svcMins, setSvcMins] = useState('30');
  const [svcPrice, setSvcPrice] = useState('50');

  const [bookModal, setBookModal] = useState(false);
  const [serviceId, setServiceId] = useState('');
  const [custName, setCustName] = useState('');
  const [custPhone, setCustPhone] = useState('');
  const [startAt, setStartAt] = useState(() => new Date(Date.now() + 3600000).toISOString().slice(0, 16));

  const loadData = useCallback(async () => {
    setLoading(true);
    setLoadError(null);
    try {
      const [sRes, bRes, brRes] = await Promise.all([
        operationsService.getServicesCatalog(),
        operationsService.getBookings(),
        coreSaasService.getBranches(),
      ]);
      const svcs = sRes.data ?? [];
      setServices(svcs);
      setBookings(bRes.data ?? []);
      setBranches(brRes.data ?? []);
      if (svcs.length > 0 && !serviceId) setServiceId(svcs[0].id);
    } catch (err) {
      setLoadError(err instanceof Error ? err.message : 'Failed to load appointments.');
    } finally {
      setLoading(false);
    }
  }, [serviceId]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  const handleCreateService = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      await operationsService.createServiceCatalog({ name: svcName, code: svcCode, durationMinutes: Number(svcMins), price: Number(svcPrice) });
      success('Service created', `${svcName} added.`);
      setSvcModal(false);
      setSvcName('');
      setSvcCode('');
      await loadData();
    } catch (err) {
      showError('Save failed', err instanceof Error ? err.message : 'Could not create service.');
    }
  };

  const handleCreateBooking = async (e: React.FormEvent) => {
    e.preventDefault();
    if (branches.length === 0) return;
    try {
      await operationsService.createBooking({
        branchId: branches[0].id,
        serviceId,
        customerName: custName,
        customerPhone: custPhone || undefined,
        startAtUtc: new Date(startAt).toISOString(),
      });
      success('Appointment booked', `Booked for ${custName}.`);
      setBookModal(false);
      setCustName('');
      await loadData();
    } catch (err) {
      showError('Booking failed', err instanceof Error ? err.message : 'Could not book appointment.');
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold tracking-tight text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
            <Calendar className="w-6 h-6 text-blue-600" />
            Appointments &amp; Bookings
          </h1>
          <p className="text-sm text-slate-500 mt-1">Manage service catalog, time slots, and conflict-checked customer appointments.</p>
        </div>
        <div className="flex gap-2">
          <Button variant="outline" leftIcon={<Plus className="w-4 h-4" />} onClick={() => setSvcModal(true)}>Add Service</Button>
          <Button variant="primary" leftIcon={<Plus className="w-4 h-4" />} onClick={() => setBookModal(true)}>Book Appointment</Button>
        </div>
      </div>

      {loading ? (
        <Card className="p-8 text-center text-sm text-slate-500">Loading appointments...</Card>
      ) : loadError ? (
        <ErrorState message={loadError} onRetry={loadData} />
      ) : (
        <Card title="Scheduled Bookings">
          <div className="space-y-2 text-sm">
            {bookings.map((b) => (
              <div key={b.id} className="p-3 rounded-xl border border-slate-200 dark:border-slate-800 flex flex-wrap items-center justify-between gap-3">
                <div>
                  <div className="flex items-center gap-2">
                    <span className="font-semibold">{b.customerName}</span>
                    <Badge variant={b.status === 'Completed' ? 'success' : 'neutral'}>{b.status}</Badge>
                  </div>
                  <p className="text-xs text-slate-500">{b.bookingNumber} • {new Date(b.startAtUtc).toLocaleString()}</p>
                </div>
                {b.status === 'Scheduled' && (
                  <div className="flex gap-2">
                    <Button size="sm" variant="outline" onClick={async () => {
                      await operationsService.updateBookingStatus(b.id, 3);
                      await loadData();
                    }}>Complete</Button>
                    <Button size="sm" variant="ghost" onClick={async () => {
                      await operationsService.updateBookingStatus(b.id, 4);
                      await loadData();
                    }}>Cancel</Button>
                  </div>
                )}
              </div>
            ))}
          </div>
        </Card>
      )}

      <Modal isOpen={svcModal} onClose={() => setSvcModal(false)} title="Add Service Catalog Item">
        <form onSubmit={handleCreateService} className="space-y-3">
          <Input label="Service Name" value={svcName} onChange={(e) => setSvcName(e.target.value)} required />
          <Input label="Code" value={svcCode} onChange={(e) => setSvcCode(e.target.value.toUpperCase())} required />
          <div className="grid grid-cols-2 gap-2">
            <Input label="Duration (min)" type="number" value={svcMins} onChange={(e) => setSvcMins(e.target.value)} required />
            <Input label="Price" type="number" step="0.01" value={svcPrice} onChange={(e) => setSvcPrice(e.target.value)} required />
          </div>
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setSvcModal(false)}>Cancel</Button>
            <Button type="submit" variant="primary">Save Service</Button>
          </div>
        </form>
      </Modal>

      <Modal isOpen={bookModal} onClose={() => setBookModal(false)} title="Book Appointment">
        <form onSubmit={handleCreateBooking} className="space-y-3">
          <div>
            <label className="block text-xs font-medium mb-1">Service</label>
            <select value={serviceId} onChange={(e) => setServiceId(e.target.value)} className="w-full rounded-xl border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-2 text-sm">
              {services.map((s) => <option key={s.id} value={s.id}>{s.name} ({s.durationMinutes}m)</option>)}
            </select>
          </div>
          <Input label="Customer Name" value={custName} onChange={(e) => setCustName(e.target.value)} required />
          <Input label="Phone" value={custPhone} onChange={(e) => setCustPhone(e.target.value)} />
          <Input label="Start Time" type="datetime-local" value={startAt} onChange={(e) => setStartAt(e.target.value)} required />
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setBookModal(false)}>Cancel</Button>
            <Button type="submit" variant="primary">Confirm Booking</Button>
          </div>
        </form>
      </Modal>
    </div>
  );
};

export default AppointmentsPage;
