import React from 'react';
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
  Info,
} from 'lucide-react';
import { Button } from '../components/common/Button';
import { Card } from '../components/common/Card';
import { useAuth } from '../context/AuthContext';

export interface ActivityItem {
  id: string;
  title: string;
  description: string;
  timestamp: string;
  category: string;
}

interface DashboardPageProps {
  sampleActivities?: ActivityItem[];
}

const defaultSampleActivities: ActivityItem[] = [
  {
    id: 'sample-1',
    title: 'Sample Job Card #1042 Updated',
    description: 'Diagnostic inspection completed (demo preview entry).',
    timestamp: '10 mins ago',
    category: 'Garage',
  },
  {
    id: 'sample-2',
    title: 'Sample Customer Invoice Issued',
    description: 'Invoice #INV-2041 queued for payment tracking (demo preview).',
    timestamp: '1 hour ago',
    category: 'Billing',
  },
  {
    id: 'sample-3',
    title: 'Sample Inventory Restock',
    description: '5W-30 synthetic oil stock threshold updated (demo preview).',
    timestamp: 'Today, 9:30 AM',
    category: 'Inventory',
  },
];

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
        <div className="flex items-center gap-2">
          <p className="text-xs font-semibold text-slate-500 dark:text-slate-400 truncate">
            {title}
          </p>
        </div>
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
      <span className="text-[10px] font-semibold uppercase tracking-wide px-2 py-0.5 rounded-full bg-slate-100 dark:bg-slate-800 text-slate-500 dark:text-slate-400 shrink-0">
        Sample Data
      </span>
    </div>
  </Card>
);

export const DashboardPage: React.FC<DashboardPageProps> = ({
  sampleActivities = defaultSampleActivities,
}) => {
  const {
    user,
    activeOrganization,
    availableOrganizations,
    openOrgSelector,
    openOrgOnboarding,
  } = useAuth();
  const navigate = useNavigate();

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
                ? `Manage operations, team workflows, and workspace settings for ${workspaceName}.`
                : 'Manage your business operations and workspace configuration from one unified platform.'}
            </p>
          </div>

          <div className="flex flex-wrap items-center gap-2.5">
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

      {/* Demo Metrics Notice */}
      <div className="flex items-center gap-2.5 px-4 py-2.5 rounded-xl bg-blue-50/70 dark:bg-blue-950/20 border border-blue-200/70 dark:border-blue-900/40 text-xs text-slate-700 dark:text-slate-300">
        <Info className="w-4 h-4 text-blue-600 dark:text-blue-400 shrink-0" />
        <span>
          <strong>Demo Metrics:</strong> Summary KPIs and recent activity below display sample placeholder data until live business modules are connected.
        </span>
      </div>

      {/* Summary KPI Cards */}
      <section aria-label="Workspace summary metrics">
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
          <SummaryCard
            title="Total Customers"
            value="148"
            helper="Preview customer directory"
            icon={<Users className="w-5 h-5" />}
          />
          <SummaryCard
            title="Active Jobs"
            value="19"
            helper="Preview service queue"
            icon={<Briefcase className="w-5 h-5" />}
          />
          <SummaryCard
            title="Monthly Revenue"
            value="$24,850"
            helper="Preview billing total"
            icon={<DollarSign className="w-5 h-5" />}
          />
          <SummaryCard
            title="Pending Payments"
            value="$3,420"
            helper="Preview open invoices"
            icon={<Clock className="w-5 h-5" />}
          />
        </div>
      </section>

      {/* Recent Activity & Quick Actions */}
      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        {/* Recent Activity (2 cols) */}
        <Card
          className="lg:col-span-2 bg-white dark:bg-slate-900 border-slate-200/90 dark:border-slate-800"
          title="Recent Activity"
          description="Sample workspace timeline preview"
          action={
            <span className="text-[10px] font-semibold uppercase tracking-wide px-2.5 py-1 rounded-full bg-slate-100 dark:bg-slate-800 text-slate-500 dark:text-slate-400">
              Sample Data
            </span>
          }
        >
          {sampleActivities.length === 0 ? (
            <div className="py-10 text-center space-y-2">
              <Activity className="w-7 h-7 text-slate-300 dark:text-slate-600 mx-auto" />
              <p className="text-sm font-medium text-slate-700 dark:text-slate-300">
                No recent activity yet
              </p>
              <p className="text-xs text-slate-500 dark:text-slate-400">
                Live operational events will appear here once business modules are active.
              </p>
            </div>
          ) : (
            <ul className="divide-y divide-slate-100 dark:divide-slate-800">
              {sampleActivities.map((item) => (
                <li key={item.id} className="py-3.5 first:pt-0 last:pb-0 flex items-start justify-between gap-4">
                  <div className="min-w-0">
                    <div className="flex items-center gap-2">
                      <p className="text-sm font-semibold text-slate-900 dark:text-slate-100 truncate">
                        {item.title}
                      </p>
                      <span className="text-[10px] font-medium px-2 py-0.5 rounded-full bg-blue-50 dark:bg-blue-950/60 text-blue-700 dark:text-blue-300 shrink-0">
                        {item.category}
                      </span>
                    </div>
                    <p className="text-xs text-slate-500 dark:text-slate-400 mt-1">
                      {item.description}
                    </p>
                  </div>
                  <span className="text-xs text-slate-400 shrink-0 whitespace-nowrap">
                    {item.timestamp}
                  </span>
                </li>
              ))}
            </ul>
          )}
        </Card>

        {/* Quick Actions (1 col) — Supported Routes & Workflows Only */}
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
    </div>
  );
};

export default DashboardPage;
