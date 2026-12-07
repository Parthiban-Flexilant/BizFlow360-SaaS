import React from 'react';
import { Navigate, useLocation, Outlet } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import { Spinner } from '../common/Spinner';
import { Building2, Plus, ArrowRight } from 'lucide-react';
import { Button } from '../common/Button';
import { OrganizationSelectModal } from './OrganizationSelectModal';
import { OnboardOrganizationModal } from './OnboardOrganizationModal';

interface ProtectedRouteProps {
  requireOrganization?: boolean;
}

export const ProtectedRoute: React.FC<ProtectedRouteProps> = ({
  requireOrganization = true,
}) => {
  const {
    isAuthenticated,
    isInitializing,
    isLoading,
    user,
    activeOrganization,
    availableOrganizations,
    isOrgSelectorOpen,
    closeOrgSelector,
    isOrgOnboardingOpen,
    closeOrgOnboarding,
    openOrgSelector,
    openOrgOnboarding,
  } = useAuth();
  const location = useLocation();

  // Only block with a full-screen spinner during initial session initialization or pre-auth loading.
  // In-session mutations (switching orgs, onboarding, logout) must not unmount the active <Outlet />.
  if (isInitializing || (!isAuthenticated && isLoading)) {
    return (
      <div
        role="status"
        aria-label="Loading session"
        className="min-h-screen flex items-center justify-center bg-slate-50 dark:bg-slate-950"
      >
        <Spinner size="lg" />
      </div>
    );
  }

  if (!isAuthenticated) {
    return <Navigate to="/login" state={{ from: location }} replace />;
  }

  const requiresOrgFallback =
    requireOrganization && !user?.isPlatformAdmin && !activeOrganization;

  return (
    <>
      {requiresOrgFallback ? (
        <div className="min-h-[60vh] flex flex-col items-center justify-center p-6 text-center">
          <div className="w-14 h-14 rounded-2xl bg-blue-100 dark:bg-blue-950/60 text-blue-600 dark:text-blue-400 flex items-center justify-center mb-4">
            <Building2 className="w-7 h-7" />
          </div>
          <h2 className="text-xl font-bold text-slate-900 dark:text-slate-100">
            Organization Workspace Required
          </h2>
          <p className="text-sm text-slate-500 dark:text-slate-400 max-w-md mt-2 leading-relaxed">
            BizFlow 360 multi-tenancy requires an active organization to isolate your records,
            branches, and transactions.
          </p>

          <div className="mt-6 flex flex-wrap gap-3 justify-center">
            {availableOrganizations.length > 0 ? (
              <Button
                variant="primary"
                rightIcon={<ArrowRight className="w-4 h-4" />}
                onClick={openOrgSelector}
              >
                Select Active Organization
              </Button>
            ) : (
              <Button
                variant="primary"
                leftIcon={<Plus className="w-4 h-4" />}
                onClick={openOrgOnboarding}
              >
                Onboard Your Organization
              </Button>
            )}
          </div>
        </div>
      ) : (
        <Outlet />
      )}

      {/* Single shared modal instances for all protected views, including the no-org fallback */}
      <OrganizationSelectModal
        isOpen={isOrgSelectorOpen}
        onClose={closeOrgSelector}
        canDismiss={Boolean(activeOrganization)}
      />

      <OnboardOrganizationModal
        isOpen={isOrgOnboardingOpen}
        onClose={closeOrgOnboarding}
        canDismiss={Boolean(activeOrganization)}
      />
    </>
  );
};

export default ProtectedRoute;
