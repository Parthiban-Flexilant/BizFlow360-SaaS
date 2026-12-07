import React, { useState } from 'react';
import {
  Component,
  CheckCircle2,
  AlertCircle,
  AlertTriangle,
  Info,
  Mail,
  Send,
  Eye,
  Trash2,
} from 'lucide-react';
import { Button } from '../components/common/Button';
import { Input } from '../components/common/Input';
import { Select } from '../components/common/Select';
import { Badge } from '../components/common/Badge';
import { Card } from '../components/common/Card';
import { Modal } from '../components/common/Modal';
import { Spinner } from '../components/common/Spinner';
import { Skeleton } from '../components/common/Skeleton';
import { Pagination } from '../components/common/Pagination';
import { EmptyState } from '../components/feedback/EmptyState';
import { ErrorState } from '../components/feedback/ErrorState';
import { useToast } from '../context/ToastContext';

export const ComponentShowcasePage: React.FC = () => {
  const [modalOpen, setModalOpen] = useState(false);
  const [modalSize, setModalSize] = useState<'sm' | 'md' | 'lg' | 'xl'>('md');
  const [btnLoading, setBtnLoading] = useState(false);
  const [currentPage, setCurrentPage] = useState(1);
  const [inputValue, setInputValue] = useState('');
  const [hasInputError, setHasInputError] = useState(false);

  const { success, error, warning, info } = useToast();

  const handleSimulateLoading = () => {
    setBtnLoading(true);
    setTimeout(() => {
      setBtnLoading(false);
      success('Operation completed', 'Button action resolved successfully.');
    }, 1800);
  };

  return (
    <div className="space-y-8 pb-12">
      {/* Header */}
      <div>
        <h1 className="text-2xl font-bold text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
          <Component className="w-6 h-6 text-blue-600" />
          Reusable UI Component System
        </h1>
        <p className="text-sm text-slate-500 dark:text-slate-400 mt-1">
          Interactive showcase of production-ready SaaS components with responsive design and theme support.
        </p>
      </div>

      {/* 1. Toast Notification System */}
      <Card
        title="1. Toast Notification System"
        description="Stackable, accessible toast notifications with auto-dismiss timers and custom styling."
      >
        <div className="flex flex-wrap gap-3">
          <Button
            variant="outline"
            leftIcon={<CheckCircle2 className="w-4 h-4 text-emerald-500" />}
            onClick={() => success('Success Toast', 'Record updated in database.')}
          >
            Trigger Success
          </Button>
          <Button
            variant="outline"
            leftIcon={<AlertCircle className="w-4 h-4 text-rose-500" />}
            onClick={() => error('Error Toast', 'Forbidden: Cross-tenant modification rejected.')}
          >
            Trigger Error
          </Button>
          <Button
            variant="outline"
            leftIcon={<AlertTriangle className="w-4 h-4 text-amber-500" />}
            onClick={() => warning('Warning Toast', 'High query load on MySQL connection pool.')}
          >
            Trigger Warning
          </Button>
          <Button
            variant="outline"
            leftIcon={<Info className="w-4 h-4 text-blue-500" />}
            onClick={() => info('Information Toast', 'Background job switched to Organization B.')}
          >
            Trigger Info
          </Button>
        </div>
      </Card>

      {/* 2. Buttons */}
      <Card
        title="2. Buttons & States"
        description="Full range of button variants, sizes, loading spinners, and icon positions."
      >
        <div className="space-y-4">
          <div className="flex flex-wrap items-center gap-3">
            <Button variant="primary">Primary</Button>
            <Button variant="secondary">Secondary</Button>
            <Button variant="outline">Outline</Button>
            <Button variant="ghost">Ghost</Button>
            <Button variant="danger" leftIcon={<Trash2 className="w-4 h-4" />}>
              Danger
            </Button>
            <Button
              variant="primary"
              isLoading={btnLoading}
              onClick={handleSimulateLoading}
              leftIcon={<Send className="w-4 h-4" />}
            >
              Simulate Loading
            </Button>
          </div>

          <div className="flex flex-wrap items-center gap-3 pt-2 border-t border-slate-100 dark:border-slate-800">
            <Button size="sm">Small (sm)</Button>
            <Button size="md">Medium (md)</Button>
            <Button size="lg">Large (lg)</Button>
            <Button disabled>Disabled</Button>
          </div>
        </div>
      </Card>

      {/* 3. Inputs & Form Controls */}
      <Card
        title="3. Inputs & Form Elements"
        description="Inputs supporting validation errors, helper text, and prefix/suffix icons."
      >
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
          <Input
            label="Email Address"
            type="email"
            placeholder="admin@bizflow360.com"
            helperText="Used for notifications and audit logging"
            leftIcon={<Mail className="w-4 h-4" />}
            required
          />

          <Input
            label="Organization Slug"
            placeholder="e.g. apex-auto"
            value={inputValue}
            onChange={(e) => {
              setInputValue(e.target.value);
              setHasInputError(e.target.value.includes(' '));
            }}
            error={hasInputError ? 'Slugs cannot contain spaces. Use hyphens.' : undefined}
            helperText="Type space to test live error validation"
          />

          <Select
            label="Business Type"
            options={[
              { value: 'auto', label: 'Automotive Repair' },
              { value: 'fleet', label: 'Fleet Maintenance' },
              { value: 'retail', label: 'Parts Retail' },
            ]}
            helperText="Determines default catalog presets"
          />
        </div>
      </Card>

      {/* 4. Badges */}
      <Card
        title="4. Status Badges"
        description="Semantic badge tags for tenant states, member roles, and system health."
      >
        <div className="flex flex-wrap items-center gap-3">
          <Badge variant="brand" dot>
            Brand Active
          </Badge>
          <Badge variant="success" dot>
            Connected
          </Badge>
          <Badge variant="warning" dot>
            Pending Review
          </Badge>
          <Badge variant="danger" dot>
            Cross-Tenant Blocked
          </Badge>
          <Badge variant="neutral">Neutral Tag</Badge>
          <Badge variant="brand" size="sm">
            Small Badge
          </Badge>
        </div>
      </Card>

      {/* 5. Modals */}
      <Card
        title="5. Accessible Modal Dialogs"
        description="Keyboard-accessible dialogs with background blur, ESC dismiss, and size options."
      >
        <div className="flex flex-wrap gap-3 items-center">
          {(['sm', 'md', 'lg', 'xl'] as const).map((size) => (
            <Button
              key={size}
              variant="outline"
              size="sm"
              leftIcon={<Eye className="w-4 h-4" />}
              onClick={() => {
                setModalSize(size);
                setModalOpen(true);
              }}
            >
              Open Modal ({size})
            </Button>
          ))}
        </div>
      </Card>

      {/* 6. Loading States & Skeletons */}
      <Card
        title="6. Loading States"
        description="Skeleton placeholders and spinners for seamless asynchronous content loading."
      >
        <div className="space-y-6">
          <div className="flex items-center gap-6">
            <Spinner size="sm" label="Small" />
            <Spinner size="md" label="Medium" />
            <Spinner size="lg" label="Large" />
          </div>

          <div className="space-y-2 pt-4 border-t border-slate-100 dark:border-slate-800">
            <p className="text-xs text-slate-500 font-medium">Skeleton Loading Shapes</p>
            <div className="flex items-center gap-4">
              <Skeleton variant="circular" width={40} height={40} />
              <div className="space-y-1.5 flex-1">
                <Skeleton variant="text" width="60%" />
                <Skeleton variant="text" width="40%" />
              </div>
            </div>
          </div>
        </div>
      </Card>

      {/* 7. Feedback & Error States */}
      <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
        <Card title="7a. Empty State Component">
          <EmptyState
            title="No Records Yet"
            description="Get started by creating your first branch or organization."
            actionLabel="Add Item"
            onAction={() => info('Action Clicked', 'Empty state action invoked.')}
          />
        </Card>

        <Card title="7b. Error State Component">
          <ErrorState
            title="Failed to Load Data"
            message="Database connection timed out while querying organization branches."
            onRetry={() => success('Retried', 'Service recovered successfully.')}
          />
        </Card>
      </div>

      {/* 8. Pagination Component */}
      <Card
        title="8. Pagination Component"
        description="Interactive page controller with bounds calculation."
      >
        <Pagination
          currentPage={currentPage}
          totalPages={5}
          pageSize={10}
          totalItems={48}
          onPageChange={(page) => {
            setCurrentPage(page);
            info('Page changed', `Navigated to page ${page}`);
          }}
        />
      </Card>

      {/* Interactive Modal Instance */}
      <Modal
        isOpen={modalOpen}
        onClose={() => setModalOpen(false)}
        size={modalSize}
        title={`Example Modal Dialog (${modalSize.toUpperCase()})`}
        description="This modal demonstrates focus trapping, escape dismissal, and responsive scaling."
        footer={
          <div className="flex items-center gap-2">
            <Button variant="outline" size="sm" onClick={() => setModalOpen(false)}>
              Cancel
            </Button>
            <Button
              variant="primary"
              size="sm"
              onClick={() => {
                setModalOpen(false);
                success('Modal Confirmed', 'The action was accepted.');
              }}
            >
              Confirm Action
            </Button>
          </div>
        }
      >
        <div className="space-y-3 text-xs text-slate-600 dark:text-slate-400">
          <p>
            BizFlow 360 uses standardized modal dialogs for high-impact confirmation flows, tenant onboarding, and detail inspections.
          </p>
          <div className="p-3 bg-slate-50 dark:bg-slate-800 rounded-lg border border-slate-200 dark:border-slate-700">
            <span className="font-semibold text-slate-800 dark:text-slate-200 block mb-1">
              Active Modal Size: {modalSize}
            </span>
            <p>
              Modals cleanly scale down on mobile viewports while respecting maximum width constraints on desktop displays.
            </p>
          </div>
        </div>
      </Modal>
    </div>
  );
};
