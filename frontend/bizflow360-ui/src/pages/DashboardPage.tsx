import React, { useCallback, useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  Users,
  Briefcase,
  DollarSign,
  Clock,
  Building2,
  Plus,
  ArrowLeftRight,
  Settings,
  Activity,
  Loader2,
  RefreshCw,
} from 'lucide-react';
import { Button } from '../components/common/Button';
import { Card } from '../components/common/Card';
import { ErrorState } from '../components/feedback/ErrorState';
import { useAuth } from '../context/AuthContext';
import { operationsService, type ExecutiveDashboardSummary } from '../api/services/operationsService';
import { coreSaasService, type AuditLogItem } from '../api/services/coreSaasService';

interface SummaryCardProps {
  title: string;
  value: string;
  helper: string;
  icon: React.ReactNode;
}

const SummaryCard: React.FC<SummaryCardProps> = ({ title, value, helper, icon }) => (
  <Card className="bg-white dark:bg-slate-900 border-slate-200/90 dark:border-slate-800 hover:border-blue-200 dark:hover:border-blue-800 transition-colors">
    <div className="flex items-start justify-between gap-3">
      <div className="min-w-0">
        <p className="text-xs font-semibold text-slate-500 dark:text-slate-400 truncate">
          {title}
        </p>
        <h3 className="text-2xl font-bold tracking-tight text-slate-900 dark:text-slate-100 mt-1.5">
          {value}
        </h3>
      </div>
      <div className="w-10 h-10 rounded-xl bg-blue-50 dark:bg-blue-950/60 text-blue-700 dark:text-blue-400 flex items-center justify-center shrink-0">
        {icon}
      </div>
    </div>
    <div className="mt-4 pt-3 border-t border-slate-100 dark:border-slate-800/80 flex items-center justify-between gap-2">
      <span className="text-xs text-slate-500 dark:text-slate-400 truncate">{helper}</span>
      <span className="text-[10px] font-semibold uppercase tracking-wide px-2 py-0.5 rounded-full bg-emerald-50 dark:bg-emerald-950/60 text-emerald-700 dark:text-emerald-300 shrink-0">
        Live DB
      </span>
    </div>
  </Card>
);

export const DashboardPage: React.FC = () => {
  const {
    user,
    activeOrganization,
    availableOrganizations,
    openOrgSelector,
    openOrgOnboarding,
  } = useAuth();
  const navigate = useNavigate();

  const [summary, setSummary] = useState<ExecutiveDashboardSummary | null>(null);
  const [activities, setActivities] = useState<AuditLogItem[]>([]);
  const [isLoading, setIsLoading] = useState(false);
  const [loadError, setLoadError] = useState<string | null>(null);

  const loadDashboard = useCallback(async () => {
    if (!activeOrganization?.id) {
      setSummary(null);
      setActivities([]);
      return;
    }
    setIsLoading(true);
    setLoadError(null);
    try {
      const [sumRes, logRes] = await Promise.all([
        operationsService.getExecutiveSummary(),
        coreSaasService.getAuditLogs(1, 5).catch(() => ({ success: false, data: null })),
      ]);
      if (!sumRes.success || !sumRes.data) {
        throw new Error(sumRes.message || 'Unable to load workspace metrics from database.');
      }
      setSummary(sumRes.data);
      setActivities(logRes.data?.items ?? []);
    } catch (err: unknown) {
      setLoadError(err instanceof Error ? err.message : 'Failed to load dashboard metrics.');
    } finally {
      setIsLoading(false);
    }
  }, [activeOrganization?.id]);

  useEffect(() => {
    void loadDashboard();
  }, [loadDashboard]);

  const greeting = user?.fullName ? `Welcome back, ${user.fullName}` : 'Welcome back';
  const workspaceName = activeOrganization?.name || null;

  return (
    <div className="space-y-6">
      {/* Welcome Header */}
      <section className="rounded-2xl bg-white dark:bg-slate-900 border border-slate-200/90 dark:border-slate-800 shadow-xs p-6 sm:p-7">
        <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-5">
          <div className="space-y-2">
            <div className="flex flex-wrap items-center gap-2">
              {workspaceName && (
                <span className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-xs font-semibold bg-blue-50 dark:bg-blue-950/60 text-blue-700 dark:text-blue-300 border border-blue-200/80 dark:border-blue-800">
                  <Building2 className="w-3.5 h-3.5" />
                  <span>{workspaceName}</span>
                </span>
              )}
              {activeOrganization?.role && (
                <span className="inline-flex items-center px-2.5 py-1 rounded-full text-xs font-medium bg-slate-100 dark:bg-slate-800 text-slate-600 dark:text-slate-300">
                  {activeOrganization.role}
                </span>
              )}
            </div>

            <h1 className="text-2xl sm:text-3xl font-bold tracking-tight text-slate-900 dark:text-slate-100">
              {greeting}
            </h1>
            <p className="text-sm text-slate-500 dark:text-slate-400 max-w-2xl">
              {workspaceName
                ? `Live database overview and operations for ${workspaceName}.`
                : 'Select or create an organization workspace to view live database metrics.'}
            </p>
          </div>

          <div className="flex flex-wrap items-center gap-2.5">
            {activeOrganization && (
              <Button
                variant="outline"
                size="md"
                leftIcon={<RefreshCw className="w-4 h-4" />}
                onClick={() => void loadDashboard()}
              >
                Refresh
              </Button>
            )}
            {availableOrganizations.length > 0 && (
              <Button
                variant="outline"
                size="md"
                leftIcon={<ArrowLeftRight className="w-4 h-4" />}
                onClick={openOrgSelector}
              >
                Switch Workspace
              </Button>
            )}
            <Button
              variant="primary"
              size="md"
              leftIcon={<Plus className="w-4 h-4" />}
              onClick={openOrgOnboarding}
            >
              Create Workspace
            </Button>
          </div>
        </div>
      </section>

      {loadError ? (
        <ErrorState title="Unable to load live dashboard" message={loadError} onRetry={() => void loadDashboard()} />
      ) : isLoading ? (
        <Card>
          <div role="status" className="py-10 flex items-center justify-center gap-2 text-sm text-slate-500">
            <Loader2 className="w-5 h-5 animate-spin text-blue-600" />
            <span>Loading live database metrics...</span>
          </div>
        </Card>
      ) : (
        <>
          {/* Live Summary KPI Cards */}
          <section aria-label="Workspace summary metrics">
            <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
              <SummaryCard
                title="Branches & Team"
                value={`${summary?.activeBranches ?? 0} / ${summary?.activeMembers ?? 0}`}
                helper="Active branches / members"
                icon={<Users className="w-5 h-5" />}
              />
              <SummaryCard
                title="Garage & Tuition"
                value={`${summary?.garageJobCards ?? 0} / ${summary?.tuitionStudents ?? 0}`}
                helper="Job cards / active students"
                icon={<Briefcase className="w-5 h-5" />}
              />
              <SummaryCard
                title="Sales Invoiced"
                value={(summary?.totalSalesAmount ?? 0).toFixed(2)}
                helper={`Products: ${summary?.activeProducts ?? 0} • Leads: ${summary?.openCrmLeads ?? 0}`}
                icon={<DollarSign className="w-5 h-5" />}
              />
              <SummaryCard
                title="Purchase Bills"
                value={(summary?.totalPurchaseBills ?? 0).toFixed(2)}
                helper={`Bookings: ${summary?.upcomingAppointments ?? 0} • Projects: ${summary?.activeProjects ?? 0}`}
                icon={<Clock className="w-5 h-5" />}
              />
            </div>
          </section>

          {/* Recent Activity & Quick Actions */}
          <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
            <Card
              className="lg:col-span-2 bg-white dark:bg-slate-900 border-slate-200/90 dark:border-slate-800"
              title="Recent Activity"
              description="Live workspace audit timeline from database"
            >
              {activities.length === 0 ? (
                <div className="py-10 text-center space-y-2">
                  <Activity className="w-7 h-7 text-slate-300 dark:text-slate-600 mx-auto" />
                  <p className="text-sm font-medium text-slate-700 dark:text-slate-300">
                    No recent activity yet
                  </p>
                  <p className="text-xs text-slate-500 dark:text-slate-400">
                    Recorded organization events will appear here automatically.
                  </p>
                </div>
              ) : (
                <ul className="divide-y divide-slate-100 dark:divide-slate-800">
                  {activities.map((item) => (
                    <li key={item.id} className="py-3.5 first:pt-0 last:pb-0 flex items-start justify-between gap-4">
                      <div className="min-w-0">
                        <div className="flex items-center gap-2">
                          <p className="text-sm font-semibold text-slate-900 dark:text-slate-100 truncate">
                            {item.action} {item.entityType}
                          </p>
                          <span className="text-[10px] font-medium px-2 py-0.5 rounded-full bg-blue-50 dark:bg-blue-950/60 text-blue-700 dark:text-blue-300 shrink-0">
                            {item.entityType}
                          </span>
                        </div>
                        <p className="text-xs text-slate-500 dark:text-slate-400 mt-1">
                          {item.summary}
                        </p>
                      </div>
                      <span className="text-xs text-slate-400 shrink-0 whitespace-nowrap">
                        {new Date(item.timestampUtc).toLocaleString()}
                      </span>
                    </li>
                  ))}
                </ul>
              )}
            </Card>

            <Card
              className="bg-white dark:bg-slate-900 border-slate-200/90 dark:border-slate-800"
              title="Quick Actions"
              description="Supported workspace actions"
            >
              <div className="space-y-2.5">
                {availableOrganizations.length > 0 && (
                  <Button
                    variant="outline"
                    fullWidth
                    size="md"
                    leftIcon={<ArrowLeftRight className="w-4 h-4" />}
                    onClick={openOrgSelector}
                    className="justify-start"
                  >
                    Switch Workspace
                  </Button>
                )}
                <Button
                  variant="outline"
                  fullWidth
                  size="md"
                  leftIcon={<Plus className="w-4 h-4" />}
                  onClick={openOrgOnboarding}
                  className="justify-start"
                >
                  Onboard New Organization
                </Button>
                <Button
                  variant="outline"
                  fullWidth
                  size="md"
                  leftIcon={<Building2 className="w-4 h-4" />}
                  onClick={() => navigate('/organizations')}
                  className="justify-start"
                >
                  View Organizations
                </Button>
                <Button
                  variant="outline"
                  fullWidth
                  size="md"
                  leftIcon={<Settings className="w-4 h-4" />}
                  onClick={() => navigate('/settings')}
                  className="justify-start"
                >
                  Workspace Settings
                </Button>
              </div>
            </Card>
          </div>
        </>
      )}
    </div>
  );
};

export default DashboardPage;
