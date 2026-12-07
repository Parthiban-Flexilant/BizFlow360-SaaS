import React from 'react';
import { useNavigate } from 'react-router-dom';
import { GitBranch, Building2, CheckCircle2, ArrowLeft } from 'lucide-react';
import { Button } from '../components/common/Button';
import { Card } from '../components/common/Card';
import { useAuth } from '../context/AuthContext';

export const BranchesPage: React.FC = () => {
  const { activeOrganization } = useAuth();
  const navigate = useNavigate();

  return (
    <div className="space-y-6">
      {/* Page Header */}
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold tracking-tight text-slate-900 dark:text-slate-100">
            Branches
          </h1>
          <p className="text-sm text-slate-500 dark:text-slate-400 mt-1">
            {activeOrganization
              ? `Manage physical locations and branches for ${activeOrganization.name}.`
              : 'Manage physical locations and branches scoped to your active workspace.'}
          </p>
        </div>
      </div>

      {/* Honest API-Unavailable / Coming Soon State */}
      <Card className="bg-white dark:bg-slate-900 border-slate-200/90 dark:border-slate-800">
        <div className="py-12 px-4 text-center max-w-lg mx-auto space-y-4">
          <div className="w-12 h-12 rounded-2xl bg-blue-50 dark:bg-blue-950/60 text-blue-700 dark:text-blue-400 flex items-center justify-center mx-auto">
            <GitBranch className="w-6 h-6" />
          </div>

          <div className="space-y-2">
            <span className="inline-flex items-center px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-slate-100 dark:bg-slate-800 text-slate-600 dark:text-slate-300">
              Coming Soon
            </span>
            <h2 className="text-lg font-bold text-slate-900 dark:text-slate-100">
              Branch Management API Not Yet Available
            </h2>
            <p className="text-sm text-slate-500 dark:text-slate-400 leading-relaxed">
              Live branch listing and multi-branch management endpoints are not yet enabled in the
              backend API. No placeholder branch records are displayed.
            </p>
          </div>

          <div className="p-3.5 rounded-xl bg-blue-50/60 dark:bg-blue-950/20 border border-blue-200/70 dark:border-blue-900/40 flex items-start gap-2.5 text-left text-xs text-slate-700 dark:text-slate-300">
            <CheckCircle2 className="w-4 h-4 text-blue-600 dark:text-blue-400 shrink-0 mt-0.5" />
            <span>
              Your initial <strong>Headquarters (HQ)</strong> branch is automatically provisioned in
              the database whenever a new organization is onboarded.
            </span>
          </div>

          <div className="pt-2 flex flex-wrap items-center justify-center gap-3">
            <Button
              variant="outline"
              size="md"
              leftIcon={<ArrowLeft className="w-4 h-4" />}
              onClick={() => navigate('/')}
            >
              Back to Dashboard
            </Button>
            <Button
              variant="primary"
              size="md"
              leftIcon={<Building2 className="w-4 h-4" />}
              onClick={() => navigate('/organizations')}
            >
              View Organizations
            </Button>
          </div>
        </div>
      </Card>
    </div>
  );
};

export default BranchesPage;
