import React, { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import {
  Building2,
  Plus,
  Search,
  Check,
  ArrowLeftRight,
  Shield,
  AlertCircle,
  Loader2,
  RefreshCw,
} from 'lucide-react';
import { Button } from '../components/common/Button';
import { Input } from '../components/common/Input';
import { Card } from '../components/common/Card';
import { useAuth } from '../context/AuthContext';
import { useToast } from '../context/ToastContext';
import { organizationService } from '../api/services/organizationService';
import type { OrganizationMembershipDto } from '../api/types';

export const OrganizationsPage: React.FC = () => {
  const {
    availableOrganizations,
    organizationsVersion,
    activeOrganization,
    selectOrganization,
    openOrgOnboarding,
  } = useAuth();
  const { success, error: toastError } = useToast();

  const [orgState, setOrgState] = useState<{
    source: 'context' | 'fetched';
    list: OrganizationMembershipDto[];
    contextVersionAtSet: number;
  }>({
    source: 'context',
    list: availableOrganizations,
    contextVersionAtSet: organizationsVersion,
  });
  const [searchTerm, setSearchTerm] = useState('');
  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [switchingOrgId, setSwitchingOrgId] = useState<string | null>(null);
  const isSwitchingRef = useRef(false);
  const organizationsVersionRef = useRef(organizationsVersion);
  const latestFetchIdRef = useRef(0);

  useEffect(() => {
    organizationsVersionRef.current = organizationsVersion;
  }, [organizationsVersion]);

  const fetchOrganizations = useCallback(async (signal?: AbortSignal) => {
    const requestId = ++latestFetchIdRef.current;
    const startContextVersion = organizationsVersionRef.current;

    try {
      const response = await organizationService.getUserOrganizations(signal);
      if (!response.success || !response.data) {
        throw new Error(response.message || 'Unable to load organizations.');
      }

      // Discard stale fetch responses if a newer fetch started or an authoritative
      // AuthContext update occurred while this request was in flight.
      if (
        requestId !== latestFetchIdRef.current ||
        organizationsVersionRef.current > startContextVersion
      ) {
        return;
      }

      setLoadError(null);
      setOrgState({
        source: 'fetched',
        list: response.data,
        contextVersionAtSet: startContextVersion,
      });
    } catch (err: unknown) {
      if (err && typeof err === 'object' && 'isCanceled' in err && (err as { isCanceled?: boolean }).isCanceled) {
        return;
      }
      if (requestId !== latestFetchIdRef.current) {
        return;
      }
      const msg = err instanceof Error ? err.message : 'Failed to load organizations.';
      setLoadError(msg);
    } finally {
      if (requestId === latestFetchIdRef.current) {
        setIsLoading(false);
      }
    }
  }, []);

  const loadOrganizations = useCallback(
    async (signal?: AbortSignal) => {
      setIsLoading(true);
      setLoadError(null);
      await fetchOrganizations(signal);
    },
    [fetchOrganizations]
  );

  useEffect(() => {
    const controller = new AbortController();
    void Promise.resolve().then(() => {
      if (!controller.signal.aborted) {
        void fetchOrganizations(controller.signal);
      }
    });
    return () => controller.abort();
  }, [fetchOrganizations]);

  // Prefer AuthContext when an authoritative context update happened after the last fetch
  // (e.g., onboarding or removal). Transient empty arrays do not increment organizationsVersion
  // and therefore cannot erase valid fetched organizations.
  const organizations = useMemo(() => {
    const rawList =
      organizationsVersion > orgState.contextVersionAtSet
        ? availableOrganizations
        : orgState.source === 'fetched'
          ? orgState.list
          : availableOrganizations;

    const deduped = new Map<string, OrganizationMembershipDto>();
    for (const org of rawList) {
      deduped.set(org.organizationId, org);
    }
    return Array.from(deduped.values());
  }, [availableOrganizations, organizationsVersion, orgState]);

  const handleSwitchWorkspace = async (orgId: string) => {
    if (isSwitchingRef.current || switchingOrgId !== null) return;

    isSwitchingRef.current = true;
    setSwitchingOrgId(orgId);
    try {
      const result = await selectOrganization(orgId);
      success(
        'Workspace Switched',
        `Active workspace is now "${result.selectedOrganization.name}".`
      );
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Failed to switch workspace.';
      toastError('Workspace Switch Failed', msg);
    } finally {
      isSwitchingRef.current = false;
      setSwitchingOrgId(null);
    }
  };

  const filteredOrgs = organizations.filter(
    (org) =>
      org.organizationName.toLowerCase().includes(searchTerm.toLowerCase()) ||
      org.organizationSlug.toLowerCase().includes(searchTerm.toLowerCase()) ||
      org.role.toLowerCase().includes(searchTerm.toLowerCase())
  );

  return (
    <div className="space-y-6">
      {/* Page Header */}
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold tracking-tight text-slate-900 dark:text-slate-100">
            Organizations
          </h1>
          <p className="text-sm text-slate-500 dark:text-slate-400 mt-1">
            View your organization memberships and switch your active workspace.
          </p>
        </div>

        <div className="flex items-center gap-2.5">
          <Button
            variant="outline"
            size="md"
            leftIcon={<RefreshCw className="w-4 h-4" />}
            onClick={() => loadOrganizations()}
            disabled={isLoading}
          >
            Refresh
          </Button>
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

      {/* Search */}
      <div className="w-full sm:w-80">
        <Input
          placeholder="Search by name, slug, or role..."
          aria-label="Search organizations"
          value={searchTerm}
          onChange={(e) => setSearchTerm(e.target.value)}
          leftIcon={<Search className="w-4 h-4" />}
        />
      </div>

      {/* Error State */}
      {loadError && (
        <div
          role="alert"
          className="p-4 rounded-xl bg-rose-50 dark:bg-rose-950/30 border border-rose-200 dark:border-rose-900/50 flex flex-col sm:flex-row sm:items-center justify-between gap-3 text-xs text-rose-700 dark:text-rose-300"
        >
          <div className="flex items-start gap-2.5">
            <AlertCircle className="w-4 h-4 shrink-0 mt-0.5" />
            <span>{loadError}</span>
          </div>
          <Button size="sm" variant="outline" onClick={() => loadOrganizations()}>
            Retry
          </Button>
        </div>
      )}

      {/* Loading / Empty / Organization Cards */}
      {isLoading && organizations.length === 0 ? (
        <Card className="bg-white dark:bg-slate-900 border-slate-200/90 dark:border-slate-800">
          <div role="status" className="py-12 flex flex-col items-center justify-center gap-3 text-slate-500 dark:text-slate-400">
            <Loader2 className="w-6 h-6 animate-spin text-blue-600" />
            <span className="text-sm font-medium">Loading organizations...</span>
          </div>
        </Card>
      ) : filteredOrgs.length === 0 ? (
        <Card className="bg-white dark:bg-slate-900 border-slate-200/90 dark:border-slate-800">
          <div className="py-12 text-center space-y-3">
            <div className="w-12 h-12 rounded-xl bg-slate-100 dark:bg-slate-800 text-slate-500 flex items-center justify-center mx-auto">
              <Building2 className="w-6 h-6" />
            </div>
            <h2 className="text-base font-semibold text-slate-900 dark:text-slate-100">
              {organizations.length === 0 ? 'No organizations yet' : 'No matching organizations'}
            </h2>
            <p className="text-xs text-slate-500 dark:text-slate-400 max-w-sm mx-auto">
              {organizations.length === 0
                ? 'Create your first organization workspace to begin managing your operations.'
                : 'Try adjusting your search query.'}
            </p>
            {organizations.length === 0 && (
              <Button variant="primary" size="sm" leftIcon={<Plus className="w-4 h-4" />} onClick={openOrgOnboarding}>
                Create Workspace
              </Button>
            )}
          </div>
        </Card>
      ) : (
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
          {filteredOrgs.map((org) => {
            const isActive = activeOrganization?.id === org.organizationId;
            const isSwitchingThis = switchingOrgId === org.organizationId;

            return (
              <Card
                key={org.organizationId}
                className={`bg-white dark:bg-slate-900 transition-all flex flex-col justify-between gap-4 ${
                  isActive
                    ? 'border-blue-600 ring-1 ring-blue-600/20 bg-blue-50/30 dark:bg-blue-950/20'
                    : 'border-slate-200/90 dark:border-slate-800 hover:border-blue-300 dark:hover:border-blue-700'
                }`}
              >
                <div className="flex items-start justify-between gap-3">
                  <div className="flex items-center gap-3 min-w-0">
                    <div
                      className={`w-10 h-10 rounded-xl flex items-center justify-center shrink-0 ${
                        isActive
                          ? 'bg-gradient-to-tr from-slate-900 to-blue-700 text-white'
                          : 'bg-slate-100 dark:bg-slate-800 text-slate-700 dark:text-slate-300'
                      }`}
                    >
                      <Building2 className="w-5 h-5" />
                    </div>
                    <div className="min-w-0">
                      <h2 className="text-sm font-bold text-slate-900 dark:text-slate-100 truncate">
                        {org.organizationName}
                      </h2>
                      <p className="text-xs text-slate-400 font-mono truncate mt-0.5">
                        /{org.organizationSlug}
                      </p>
                    </div>
                  </div>

                  {isActive && (
                    <span className="inline-flex items-center gap-1 shrink-0 text-[11px] font-semibold text-blue-700 dark:text-blue-300 bg-blue-100 dark:bg-blue-900/50 px-2.5 py-0.5 rounded-full">
                      <Check className="w-3 h-3" /> Active Workspace
                    </span>
                  )}
                </div>

                <div className="pt-3 border-t border-slate-100 dark:border-slate-800 flex items-center justify-between gap-3">
                  <span className="inline-flex items-center gap-1.5 text-xs font-medium text-slate-600 dark:text-slate-400">
                    <Shield className="w-3.5 h-3.5 text-blue-600 dark:text-blue-400" />
                    {org.role}
                  </span>

                  {isActive ? (
                    <span className="text-xs font-semibold text-blue-700 dark:text-blue-400">
                      Current
                    </span>
                  ) : (
                    <Button
                      size="sm"
                      variant="outline"
                      isLoading={isSwitchingThis}
                      disabled={switchingOrgId !== null}
                      leftIcon={<ArrowLeftRight className="w-3.5 h-3.5" />}
                      onClick={() => handleSwitchWorkspace(org.organizationId)}
                    >
                      Switch Workspace
                    </Button>
                  )}
                </div>
              </Card>
            );
          })}
        </div>
      )}
    </div>
  );
};

export default OrganizationsPage;
