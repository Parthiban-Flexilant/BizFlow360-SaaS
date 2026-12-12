import React, { useRef, useState } from 'react';
import {
  Building2,
  CheckCircle2,
  AlertCircle,
  Sparkles,
  Globe,
  Mail,
  Phone,
  FileText,
} from 'lucide-react';
import { Modal } from '../common/Modal';
import { Button } from '../common/Button';
import { Input } from '../common/Input';
import { Select, type SelectOption } from '../common/Select';
import { useAuth } from '../../context/AuthContext';
import { useToast } from '../../context/ToastContext';
import { BusinessType, type OnboardOrganizationRequest } from '../../api/types';

interface OnboardOrganizationModalProps {
  isOpen: boolean;
  onClose?: () => void;
  canDismiss?: boolean;
}

const SLUG_REGEX = /^[a-z0-9-]+$/;

const businessTypeOptions: SelectOption[] = [
  { value: String(BusinessType.AutomotiveRepair), label: 'Automotive Repair & Services' },
  { value: String(BusinessType.AutoDealership), label: 'Auto Dealership & Sales' },
  { value: String(BusinessType.Retail), label: 'Retail & Merchandising' },
  { value: String(BusinessType.Wholesale), label: 'Wholesale & Distribution' },
  { value: String(BusinessType.Manufacturing), label: 'Manufacturing' },
  { value: String(BusinessType.ProfessionalServices), label: 'Professional Services' },
  { value: String(BusinessType.Logistics), label: 'Logistics & Fleet' },
  { value: String(BusinessType.Education), label: 'Education & Tuition Centre' },
  { value: String(BusinessType.Other), label: 'Other Commercial Business' },
];

export const OnboardOrganizationModal: React.FC<OnboardOrganizationModalProps> = ({
  isOpen,
  onClose,
  canDismiss = false,
}) => {
  const { onboardOrganization } = useAuth();
  const { success, error: toastError } = useToast();

  const [name, setName] = useState('');
  const [slug, setSlug] = useState('');
  const [businessType, setBusinessType] = useState<BusinessType>(BusinessType.AutomotiveRepair);
  const [email, setEmail] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [taxNumber, setTaxNumber] = useState('');
  const [currency, setCurrency] = useState('USD');
  const [timeZone, setTimeZone] = useState('UTC');

  const [isSubmitting, setIsSubmitting] = useState(false);
  const isSubmittingRef = useRef(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  const handleNameChange = (val: string) => {
    setName(val);
    const autoSlug = val
      .toLowerCase()
      .trim()
      .replace(/[^a-z0-9]+/g, '-')
      .replace(/^-|-$/g, '');
    setSlug(autoSlug);
  };

  const resetForm = () => {
    setName('');
    setSlug('');
    setBusinessType(BusinessType.AutomotiveRepair);
    setEmail('');
    setPhoneNumber('');
    setTaxNumber('');
    setCurrency('USD');
    setTimeZone('UTC');
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (isSubmittingRef.current || isSubmitting) return;

    setErrorMessage(null);

    const trimmedName = name.trim();
    const trimmedSlug = slug.trim().toLowerCase();

    if (!trimmedName) {
      setErrorMessage('Organization name is required.');
      return;
    }

    if (!trimmedSlug) {
      setErrorMessage('Organization slug is required.');
      return;
    }

    if (!SLUG_REGEX.test(trimmedSlug)) {
      setErrorMessage('Slug may only contain lowercase alphanumeric characters and hyphens.');
      return;
    }

    const payload: OnboardOrganizationRequest = {
      name: trimmedName,
      slug: trimmedSlug,
      businessType: Number(businessType) as BusinessType,
      currency: currency.trim().toUpperCase() || 'USD',
      timeZone: timeZone.trim() || 'UTC',
    };

    if (email.trim()) payload.email = email.trim();
    if (phoneNumber.trim()) payload.phoneNumber = phoneNumber.trim();
    if (taxNumber.trim()) payload.taxNumber = taxNumber.trim();

    isSubmittingRef.current = true;
    setIsSubmitting(true);

    try {
      const res = await onboardOrganization(payload);

      success(
        'Organization Created',
        `Successfully provisioned "${res.name}". You are now scoped into this organization.`
      );

      resetForm();
      if (onClose) onClose();
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Failed to onboard organization.';
      setErrorMessage(msg);
      toastError('Onboarding Failed', msg);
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
      ariaLabelledBy="org-onboard-heading"
      size="lg"
    >
      <div className="space-y-6 bg-white dark:bg-slate-900">
        {/* BizFlow360 Branding & Header */}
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
            <h2 id="org-onboard-heading" className="text-xl font-bold tracking-tight text-slate-900 dark:text-slate-100">
              Create Your Workspace
            </h2>
            <p className="text-sm text-slate-500 dark:text-slate-400 mt-1">
              Set up your business workspace to get started.
            </p>
          </div>
        </div>

        <form onSubmit={handleSubmit} className="space-y-4" noValidate>
          {errorMessage && (
            <div
              role="alert"
              className="p-3.5 rounded-xl bg-rose-50 dark:bg-rose-950/30 border border-rose-200 dark:border-rose-900/50 flex items-start gap-2.5 text-xs text-rose-700 dark:text-rose-300"
            >
              <AlertCircle className="w-4 h-4 shrink-0 mt-0.5" />
              <div className="flex-1 leading-relaxed">{errorMessage}</div>
            </div>
          )}

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <Input
              label="Organization Name"
              placeholder="e.g. Apex Global Logistics"
              value={name}
              onChange={(e) => handleNameChange(e.target.value)}
              disabled={isSubmitting}
              required
              autoFocus
            />

            <Input
              label="Organization Slug"
              placeholder="e.g. apex-global"
              value={slug}
              onChange={(e) => setSlug(e.target.value)}
              helperText="Lowercase letters, numbers, and hyphens only."
              disabled={isSubmitting}
              required
            />
          </div>

          <Select
            label="Business Type"
            options={businessTypeOptions}
            value={String(businessType)}
            onChange={(e) => setBusinessType(Number(e.target.value) as BusinessType)}
            disabled={isSubmitting}
            required
          />

          {/* Optional Business Details */}
          <div className="pt-2 space-y-3.5 border-t border-slate-100 dark:border-slate-800">
            <p className="text-xs font-semibold uppercase tracking-wider text-slate-400">
              Optional Business Details
            </p>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3.5">
              <Input
                label="Business Email"
                type="email"
                placeholder="contact@company.com"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                leftIcon={<Mail className="w-4 h-4" />}
                disabled={isSubmitting}
              />

              <Input
                label="Phone Number"
                type="tel"
                placeholder="+1-555-010-0000"
                value={phoneNumber}
                onChange={(e) => setPhoneNumber(e.target.value)}
                leftIcon={<Phone className="w-4 h-4" />}
                disabled={isSubmitting}
              />
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-3 gap-3.5">
              <Input
                label="Tax Number"
                placeholder="TAX-12345"
                value={taxNumber}
                onChange={(e) => setTaxNumber(e.target.value)}
                leftIcon={<FileText className="w-4 h-4" />}
                disabled={isSubmitting}
              />

              <Input
                label="Currency"
                placeholder="USD"
                maxLength={3}
                value={currency}
                onChange={(e) => setCurrency(e.target.value)}
                disabled={isSubmitting}
              />

              <Input
                label="Time Zone"
                placeholder="UTC"
                value={timeZone}
                onChange={(e) => setTimeZone(e.target.value)}
                leftIcon={<Globe className="w-4 h-4" />}
                disabled={isSubmitting}
              />
            </div>
          </div>

          {/* Automatic Headquarters Note */}
          <div className="p-3.5 rounded-xl bg-blue-50/60 dark:bg-blue-950/20 border border-blue-200/70 dark:border-blue-900/40 flex items-start gap-2.5 text-xs text-slate-700 dark:text-slate-300">
            <CheckCircle2 className="w-4 h-4 text-blue-600 dark:text-blue-400 shrink-0 mt-0.5" />
            <span>
              An initial <strong>Headquarters (HQ)</strong> branch is created automatically for your
              workspace. No manual branch setup is required.
            </span>
          </div>

          <div className="pt-4 border-t border-slate-100 dark:border-slate-800 flex justify-end gap-2.5">
            {canDismiss && onClose && (
              <Button
                type="button"
                variant="outline"
                size="md"
                disabled={isSubmitting}
                onClick={onClose}
              >
                Cancel
              </Button>
            )}
            <Button
              type="submit"
              variant="primary"
              size="md"
              isLoading={isSubmitting}
              disabled={isSubmitting}
              leftIcon={<Sparkles className="w-4 h-4" />}
            >
              Create Workspace
            </Button>
          </div>
        </form>
      </div>
    </Modal>
  );
};
