import React, { useRef, useState } from 'react';
import { Building2, ArrowRight, Shield, Plus, Check, AlertCircle, Loader2 } from 'lucide-react';
import { Modal } from '../common/Modal';
import { Button } from '../common/Button';
import { useAuth } from '../../context/AuthContext';
import { useToast } from '../../context/ToastContext';

interface OrganizationSelectModalProps {
  isOpen: boolean;
  onClose?: () => void;
  canDismiss?: boolean;
}

export const OrganizationSelectModal: React.FC<OrganizationSelectModalProps> = ({
  isOpen,
  onClose,
  canDismiss = false,
}) => {
  const {
    availableOrganizations,
    activeOrganization,
    isLoading,
    selectOrganization,
    openOrgOnboarding,
  } = useAuth();
  const [selectedOrgId, setSelectedOrgId] = useState<string | null>(
    activeOrganization?.id || null
  );
  const [isSubmitting, setIsSubmitting] = useState(false);
  const isSubmittingRef = useRef(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const { success, error: toastError } = useToast();

  const handleSelect = async (orgId: string) => {
    if (isSubmittingRef.current || isSubmitting) return;

    setErrorMessage(null);
    setSelectedOrgId(orgId);
    isSubmittingRef.current = true;
    setIsSubmitting(true);

    try {
      const res = await selectOrganization(orgId);
      success(
        'Organization Active',
        `Switched to organization "${res.selectedOrganization.name}".`
      );
      if (onClose) onClose();
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Failed to select organization.';
      setErrorMessage(msg);
      toastError('Selection Failed', msg);
    } finally {
      isSubmittingRef.current = false;
      setIsSubmitting(false);
    }
  };

  return (
    <Modal
      isOpen={isOpen}
      onClose={() => {
        if (canDismiss && !isSubmitting && onClose) onClose();
      }}
      ariaLabelledBy="org-select-heading"
      size="lg"
    >
      <div className="space-y-6 bg-white dark:bg-slate-900">
        {/* BizFlow360 Branding & Heading */}
        <div className="flex flex-col gap-3 border-b border-slate-100 dark:border-slate-800 pb-5">
          <div className="flex items-center gap-2.5">
            <div className="w-8 h-8 rounded-lg bg-gradient-to-tr from-slate-900 via-blue-900 to-indigo-700 text-white flex items-center justify-center shadow-sm">
              <Building2 className="w-4 h-4" />
            </div>
            <span className="text-sm font-bold tracking-tight text-slate-900 dark:text-slate-100">
              BizFlow360
            </span>
          </div>

          <div>
            <h2 id="org-select-heading" className="text-xl font-bold tracking-tight text-slate-900 dark:text-slate-100">
              Choose Your Workspace
            </h2>
            <p className="text-sm text-slate-500 dark:text-slate-400 mt-1">
              Select the organization you want to work with.
            </p>
          </div>
        </div>

        {/* Inline Error Alert */}
        {errorMessage && (
          <div
            role="alert"
            className="p-3.5 rounded-xl bg-rose-50 dark:bg-rose-950/30 border border-rose-200 dark:border-rose-900/50 flex items-start gap-2.5 text-xs text-rose-700 dark:text-rose-300"
          >
            <AlertCircle className="w-4 h-4 shrink-0 mt-0.5" />
            <div className="flex-1 leading-relaxed">{errorMessage}</div>
          </div>
        )}

        {/* States: Loading / Empty / Organization Cards */}
        {isLoading && availableOrganizations.length === 0 ? (
          <div
            role="status"
            className="py-10 flex flex-col items-center justify-center gap-3 text-slate-500 dark:text-slate-400"
          >
            <Loader2 className="w-6 h-6 animate-spin text-blue-600" />
            <span className="text-sm font-medium">Loading your workspaces...</span>
          </div>
        ) : availableOrganizations.length === 0 ? (
          <div className="py-8 px-4 rounded-xl border border-dashed border-slate-200 dark:border-slate-800 bg-slate-50/70 dark:bg-slate-900/50 text-center space-y-3">
            <p className="text-sm font-semibold text-slate-800 dark:text-slate-200">
              No organizations available
            </p>
            <p className="text-xs text-slate-500 dark:text-slate-400 max-w-sm mx-auto">
              You are not a member of any active organization yet. Create your first organization workspace to continue.
            </p>
            <Button
              size="sm"
              variant="primary"
              leftIcon={<Plus className="w-3.5 h-3.5" />}
              onClick={() => {
                if (onClose) onClose();
                openOrgOnboarding();
              }}
            >
              Create Organization
            </Button>
          </div>
        ) : (
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 max-h-80 overflow-y-auto pr-1">
            {availableOrganizations.map((org) => {
              const isCurrent = activeOrganization?.id === org.organizationId;
              const isProcessing = isSubmitting && selectedOrgId === org.organizationId;
              const isSelected = isCurrent || isProcessing;

              return (
                <button
                  key={org.organizationId}
                  type="button"
                  disabled={isSubmitting}
                  aria-busy={isProcessing}
                  onClick={() => handleSelect(org.organizationId)}
                  className={`group w-full text-left p-4 rounded-xl border transition-all duration-150 flex flex-col justify-between gap-3 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-blue-600 focus-visible:ring-offset-2 dark:focus-visible:ring-offset-slate-900 disabled:cursor-not-allowed disabled:opacity-65 ${
                    isSelected
                      ? 'border-blue-600 bg-blue-50/60 dark:bg-blue-950/25 shadow-sm ring-1 ring-blue-600/20'
                      : 'border-slate-200 dark:border-slate-800 bg-white dark:bg-slate-900 hover:border-blue-300 dark:hover:border-blue-700 hover:shadow-sm'
                  }`}
                >
                  <div className="flex items-start justify-between gap-3 w-full">
                    <div className="flex items-center gap-3 min-w-0">
                      <div
                        className={`w-10 h-10 rounded-lg flex items-center justify-center shrink-0 transition-colors ${
                          isSelected
                            ? 'bg-gradient-to-tr from-slate-900 to-blue-700 text-white'
                            : 'bg-slate-100 dark:bg-slate-800 text-slate-700 dark:text-slate-300 group-hover:bg-blue-50 dark:group-hover:bg-blue-950/40 group-hover:text-blue-700'
                        }`}
                      >
                        <Building2 className="w-4 h-4" />
                      </div>
                      <div className="min-w-0">
                        <p className="font-semibold text-sm text-slate-900 dark:text-slate-100 truncate">
                          {org.organizationName}
                        </p>
                        <p className="text-xs text-slate-400 font-mono truncate mt-0.5">
                          /{org.organizationSlug}
                        </p>
                      </div>
                    </div>

                    {isCurrent && (
                      <span className="inline-flex items-center gap-1 shrink-0 text-[11px] font-semibold text-blue-700 dark:text-blue-300 bg-blue-100 dark:bg-blue-900/50 px-2 py-0.5 rounded-full">
                        <Check className="w-3 h-3" /> Active
                      </span>
                    )}
                  </div>

                  <div className="flex items-center justify-between pt-2.5 border-t border-slate-100 dark:border-slate-800/80 w-full">
                    <span className="inline-flex items-center gap-1.5 text-xs font-medium text-slate-600 dark:text-slate-400">
                      <Shield className="w-3.5 h-3.5 text-blue-600 dark:text-blue-400" />
                      {org.role}
                    </span>

                    <span className="inline-flex items-center gap-1 text-xs font-semibold text-blue-700 dark:text-blue-400">
                      {isProcessing ? (
                        <>
                          <Loader2 className="w-3.5 h-3.5 animate-spin" />
                          <span>Connecting...</span>
                        </>
                      ) : (
                        <>
                          <span>{isCurrent ? 'Current' : 'Enter workspace'}</span>
                          <ArrowRight className="w-3.5 h-3.5 transition-transform group-hover:translate-x-0.5" />
                        </>
                      )}
                    </span>
                  </div>
                </button>
              );
            })}
          </div>
        )}

        {/* Footer Onboarding Action */}
        <div className="pt-3 border-t border-slate-100 dark:border-slate-800 flex flex-col sm:flex-row sm:items-center justify-between gap-2">
          <p className="text-xs text-slate-500 dark:text-slate-400">
            Need a new workspace for another branch or business?
          </p>
          <Button
            size="sm"
            variant="ghost"
            disabled={isSubmitting}
            leftIcon={<Plus className="w-3.5 h-3.5" />}
            onClick={() => {
              if (onClose) onClose();
              openOrgOnboarding();
            }}
          >
            Create Organization
          </Button>
        </div>
      </div>
    </Modal>
  );
};
