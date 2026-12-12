import React, { useCallback, useEffect, useState } from 'react';
import { BarChart3, RefreshCw } from 'lucide-react';
import { Card } from '../components/common/Card';
import { Button } from '../components/common/Button';
import { ErrorState } from '../components/feedback/ErrorState';
import { operationsService, type ExecutiveDashboardSummary } from '../api/services/operationsService';

export const ReportsPage: React.FC = () => {
  const [summary, setSummary] = useState<ExecutiveDashboardSummary | null>(null);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  const loadData = useCallback(async () => {
    setLoading(true);
    setLoadError(null);
    try {
      const res = await operationsService.getExecutiveSummary();
      setSummary(res.data ?? null);
    } catch (err) {
      setLoadError(err instanceof Error ? err.message : 'Failed to load executive summary.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadData();
  }, [loadData]);

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold tracking-tight text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
            <BarChart3 className="w-6 h-6 text-blue-600" />
            Executive Reports &amp; Analytics
          </h1>
          <p className="text-sm text-slate-500 mt-1">Real-time organization-scoped metrics across Core SaaS, Garage, Tuition, and Operations modules.</p>
        </div>
        <Button variant="outline" leftIcon={<RefreshCw className="w-4 h-4" />} onClick={loadData}>Refresh</Button>
      </div>

      {loading ? (
        <Card className="p-8 text-center text-sm text-slate-500">Loading reports...</Card>
      ) : loadError ? (
        <ErrorState message={loadError} onRetry={loadData} />
      ) : summary ? (
        <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
          {[
            { label: 'Active Branches', val: summary.activeBranches },
            { label: 'Team Members', val: summary.activeMembers },
            { label: 'Inventory SKUs', val: summary.activeProducts },
            { label: 'Sales Invoiced', val: summary.totalSalesAmount.toFixed(2) },
            { label: 'Purchase Bills', val: summary.totalPurchaseBills.toFixed(2) },
            { label: 'Open CRM Leads', val: summary.openCrmLeads },
            { label: 'Upcoming Bookings', val: summary.upcomingAppointments },
            { label: 'Active Employees', val: summary.activeEmployees },
            { label: 'Active Projects', val: summary.activeProjects },
            { label: 'Stored Documents', val: summary.storedDocuments },
            { label: 'Garage Job Cards', val: summary.garageJobCards },
            { label: 'Tuition Students', val: summary.tuitionStudents },
          ].map((kpi) => (
            <Card key={kpi.label} className="p-4">
              <p className="text-xs text-slate-500">{kpi.label}</p>
              <p className="text-2xl font-bold mt-1 text-slate-900 dark:text-slate-100">{kpi.val}</p>
            </Card>
          ))}
        </div>
      ) : null}
    </div>
  );
};

export default ReportsPage;
