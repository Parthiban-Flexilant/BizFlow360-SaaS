import React, { useCallback, useEffect, useState } from 'react';
import { Wrench, ClipboardCheck, FileText, Bell, Package } from 'lucide-react';
import { Card } from '../components/common/Card';
import { Button } from '../components/common/Button';
import { Input } from '../components/common/Input';
import { Badge } from '../components/common/Badge';
import { ErrorState } from '../components/feedback/ErrorState';
import { useToast } from '../context/ToastContext';
import {
  garageProService,
  type GarageEstimateItem,
  type GarageProDashboard,
  type GarageServicePackageItem,
  type GarageServiceReminder,
  type GarageVehicleInspection,
} from '../api/services/garageProService';

type Tab = 'overview' | 'packages' | 'inspections' | 'estimates' | 'reminders';

export const GarageWorkshopPage: React.FC = () => {
  const { success, error: showError } = useToast();
  const [tab, setTab] = useState<Tab>('overview');
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [dashboard, setDashboard] = useState<GarageProDashboard | null>(null);
  const [packages, setPackages] = useState<GarageServicePackageItem[]>([]);
  const [inspections, setInspections] = useState<GarageVehicleInspection[]>([]);
  const [estimates, setEstimates] = useState<GarageEstimateItem[]>([]);
  const [reminders, setReminders] = useState<GarageServiceReminder[]>([]);

  const [pkgCode, setPkgCode] = useState('');
  const [pkgName, setPkgName] = useState('');
  const [pkgCategory, setPkgCategory] = useState('Periodic Service');
  const [pkgLabour, setPkgLabour] = useState('500');
  const [pkgParts, setPkgParts] = useState('1200');

  const [inspJobId, setInspJobId] = useState('');
  const [inspName, setInspName] = useState('');
  const [inspCondition, setInspCondition] = useState('Good');

  const [estJobId, setEstJobId] = useState('');
  const [estLabour, setEstLabour] = useState('0');
  const [estParts, setEstParts] = useState('0');
  const [estTax, setEstTax] = useState('0');

  const loadAll = useCallback(async () => {
    setLoading(true);
    setLoadError(null);
    try {
      const [dashRes, pkgRes, inspRes, estRes, remRes] = await Promise.all([
        garageProService.getDashboard(),
        garageProService.getPackages(true),
        garageProService.getInspections(),
        garageProService.getEstimates(),
        garageProService.getReminders(),
      ]);
      setDashboard(dashRes.data ?? null);
      setPackages(pkgRes.data ?? []);
      setInspections(inspRes.data ?? []);
      setEstimates(estRes.data ?? []);
      setReminders(remRes.data ?? []);
    } catch (err) {
      setLoadError(err instanceof Error ? err.message : 'Failed to load workshop operations.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadAll();
  }, [loadAll]);

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold tracking-tight text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
          <Wrench className="w-6 h-6 text-blue-600" />
          Garage Workshop Pro
        </h1>
        <p className="text-sm text-slate-500 dark:text-slate-400 mt-1">
          Technician workload, service packages, digital vehicle inspections (DVI), customer estimates, and service reminders.
        </p>
      </div>

      <div className="flex flex-wrap gap-2">
        {[
          { key: 'overview' as Tab, label: 'Workshop Overview', icon: Wrench },
          { key: 'packages' as Tab, label: 'Service Packages', icon: Package },
          { key: 'inspections' as Tab, label: 'DVI Inspections', icon: ClipboardCheck },
          { key: 'estimates' as Tab, label: 'Estimates & Approvals', icon: FileText },
          { key: 'reminders' as Tab, label: 'Service Reminders', icon: Bell },
        ].map((item) => {
          const Icon = item.icon;
          return (
            <Button key={item.key} size="sm" variant={tab === item.key ? 'primary' : 'outline'} leftIcon={<Icon className="w-4 h-4" />} onClick={() => setTab(item.key)}>
              {item.label}
            </Button>
          );
        })}
      </div>

      {loading ? (
        <Card className="p-8 text-center text-sm text-slate-500">Loading workshop data...</Card>
      ) : loadError ? (
        <ErrorState message={loadError} onRetry={loadAll} />
      ) : (
        <>
          {tab === 'overview' && dashboard && (
            <div className="space-y-6">
              <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
                <Card><p className="text-xs text-slate-500">Open / Active Jobs</p><p className="text-2xl font-bold mt-1">{dashboard.openJobs + dashboard.inProgressJobs}</p></Card>
                <Card><p className="text-xs text-slate-500">Waiting For Parts</p><p className="text-2xl font-bold mt-1">{dashboard.waitingForPartsJobs}</p></Card>
                <Card><p className="text-xs text-slate-500">Pending Estimates</p><p className="text-2xl font-bold mt-1">{dashboard.pendingEstimates}</p></Card>
                <Card><p className="text-xs text-slate-500">Total Workshop Billed</p><p className="text-2xl font-bold mt-1">{dashboard.totalRevenue.toFixed(2)}</p></Card>
              </div>
              <Card title="Technician Workload">
                {dashboard.technicianWorkload.length === 0 ? (
                  <p className="text-sm text-slate-500">No technician assignments recorded yet.</p>
                ) : (
                  <div className="space-y-2">
                    {dashboard.technicianWorkload.map((t) => (
                      <div key={t.technicianName} className="p-3 rounded-xl border border-slate-200 dark:border-slate-800 flex items-center justify-between text-sm">
                        <span className="font-medium">{t.technicianName}</span>
                        <div className="flex gap-4 text-xs text-slate-500">
                          <span>Open: {t.openJobs}</span>
                          <span>Completed: {t.completedJobs}</span>
                          <span className="font-semibold text-slate-900 dark:text-slate-100">Billed: {t.totalBilled.toFixed(2)}</span>
                        </div>
                      </div>
                    ))}
                  </div>
                )}
              </Card>
            </div>
          )}

          {tab === 'packages' && (
            <Card title="Service Packages & Labour Catalogue">
              <form
                onSubmit={async (e) => {
                  e.preventDefault();
                  try {
                    await garageProService.createPackage({
                      code: pkgCode,
                      name: pkgName,
                      category: pkgCategory,
                      defaultLabourAmount: Number(pkgLabour),
                      defaultPartsAmount: Number(pkgParts),
                      estimatedHours: 2,
                    });
                    success('Package added', `${pkgName} created.`);
                    setPkgCode('');
                    setPkgName('');
                    await loadAll();
                  } catch (err) {
                    showError('Package error', err instanceof Error ? err.message : 'Error');
                  }
                }}
                className="grid grid-cols-1 md:grid-cols-5 gap-3 mb-4"
              >
                <Input placeholder="Code (e.g. OIL-SVC)" value={pkgCode} onChange={(e) => setPkgCode(e.target.value)} required />
                <Input placeholder="Package Name" value={pkgName} onChange={(e) => setPkgName(e.target.value)} required />
                <Input placeholder="Category" value={pkgCategory} onChange={(e) => setPkgCategory(e.target.value)} />
                <Input placeholder="Labour" type="number" value={pkgLabour} onChange={(e) => setPkgLabour(e.target.value)} />
                <Input placeholder="Parts" type="number" value={pkgParts} onChange={(e) => setPkgParts(e.target.value)} />
                <Button type="submit" variant="primary">Add Package</Button>
              </form>
              <div className="space-y-2">
                {packages.map((p) => (
                  <div key={p.id} className="p-3 rounded-xl border border-slate-200 dark:border-slate-800 flex items-center justify-between text-sm">
                    <div>
                      <span className="font-semibold">{p.code} — {p.name}</span>
                      <p className="text-xs text-slate-500">{p.category} • Labour: {p.defaultLabourAmount.toFixed(2)} • Parts: {p.defaultPartsAmount.toFixed(2)}</p>
                    </div>
                    <Badge variant={p.isActive ? 'success' : 'neutral'}>{p.isActive ? 'Active' : 'Inactive'}</Badge>
                  </div>
                ))}
              </div>
            </Card>
          )}

          {tab === 'inspections' && (
            <Card title="Digital Vehicle Inspections (DVI)">
              <form
                onSubmit={async (e) => {
                  e.preventDefault();
                  try {
                    await garageProService.createInspection({
                      jobCardId: inspJobId,
                      inspectorName: inspName,
                      fuelLevel: 'Half',
                      overallCondition: inspCondition,
                      items: [
                        { checkPoint: 'Brakes & Pads', rating: 'Pass' },
                        { checkPoint: 'Engine Oil & Coolant', rating: 'Pass' },
                      ],
                    });
                    success('Inspection saved', 'DVI recorded.');
                    setInspJobId('');
                    setInspName('');
                    await loadAll();
                  } catch (err) {
                    showError('Inspection error', err instanceof Error ? err.message : 'Error');
                  }
                }}
                className="grid grid-cols-1 md:grid-cols-4 gap-3 mb-4"
              >
                <Input placeholder="Job Card ID (UUID)" value={inspJobId} onChange={(e) => setInspJobId(e.target.value)} required />
                <Input placeholder="Inspector Name" value={inspName} onChange={(e) => setInspName(e.target.value)} required />
                <Input placeholder="Condition (Good/Fair)" value={inspCondition} onChange={(e) => setInspCondition(e.target.value)} />
                <Button type="submit" variant="primary">Record DVI</Button>
              </form>
              <div className="space-y-2">
                {inspections.map((i) => (
                  <div key={i.id} className="p-3 rounded-xl border border-slate-200 dark:border-slate-800 text-xs flex justify-between">
                    <span>Inspector: <strong>{i.inspectorName}</strong> • Condition: {i.overallCondition} • Checks: {i.items.length}</span>
                    <span className="text-slate-400">{new Date(i.inspectedAtUtc).toLocaleString()}</span>
                  </div>
                ))}
              </div>
            </Card>
          )}

          {tab === 'estimates' && (
            <Card title="Customer Estimates & Approvals">
              <form
                onSubmit={async (e) => {
                  e.preventDefault();
                  try {
                    await garageProService.createEstimate({
                      jobCardId: estJobId,
                      estimatedLabour: Number(estLabour),
                      estimatedParts: Number(estParts),
                      taxAmount: Number(estTax),
                    });
                    success('Estimate created', 'Estimate saved as Draft.');
                    setEstJobId('');
                    await loadAll();
                  } catch (err) {
                    showError('Estimate error', err instanceof Error ? err.message : 'Error');
                  }
                }}
                className="grid grid-cols-1 md:grid-cols-5 gap-3 mb-4"
              >
                <Input placeholder="Job Card ID (UUID)" value={estJobId} onChange={(e) => setEstJobId(e.target.value)} required />
                <Input placeholder="Labour" type="number" value={estLabour} onChange={(e) => setEstLabour(e.target.value)} />
                <Input placeholder="Parts" type="number" value={estParts} onChange={(e) => setEstParts(e.target.value)} />
                <Input placeholder="Tax" type="number" value={estTax} onChange={(e) => setEstTax(e.target.value)} />
                <Button type="submit" variant="primary">Create Estimate</Button>
              </form>
              <div className="space-y-2">
                {estimates.map((e) => (
                  <div key={e.id} className="p-3 rounded-xl border border-slate-200 dark:border-slate-800 flex items-center justify-between text-xs">
                    <div>
                      <span className="font-semibold">{e.estimateNumber}</span> • Total: {e.totalAmount.toFixed(2)}
                    </div>
                    <div className="flex items-center gap-2">
                      <Badge variant={e.status === 'Approved' ? 'success' : e.status === 'Declined' ? 'danger' : 'warning'}>{e.status}</Badge>
                      {e.status === 'Draft' && (
                        <Button size="sm" variant="outline" onClick={async () => { await garageProService.updateEstimateStatus(e.id, 'Approved'); await loadAll(); }}>
                          Approve
                        </Button>
                      )}
                    </div>
                  </div>
                ))}
              </div>
            </Card>
          )}

          {tab === 'reminders' && (
            <Card title="Service Reminders">
              {reminders.length === 0 ? (
                <p className="text-sm text-slate-500">No service reminders scheduled.</p>
              ) : (
                <div className="space-y-2">
                  {reminders.map((r) => (
                    <div key={r.id} className="p-3 rounded-xl border border-slate-200 dark:border-slate-800 flex items-center justify-between text-xs">
                      <span><strong>{r.reminderType}</strong> • Due {new Date(r.dueDateUtc).toLocaleDateString()}</span>
                      <Badge variant={r.status === 'Completed' ? 'success' : 'warning'}>{r.status}</Badge>
                    </div>
                  ))}
                </div>
              )}
            </Card>
          )}
        </>
      )}
    </div>
  );
};

export default GarageWorkshopPage;