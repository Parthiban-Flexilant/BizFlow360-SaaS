import React, { useCallback, useEffect, useState } from 'react';
import { Building2, Save } from 'lucide-react';
import { Card } from '../../components/common/Card';
import { Button } from '../../components/common/Button';
import { Input } from '../../components/common/Input';
import { ErrorState } from '../../components/feedback/ErrorState';
import { useToast } from '../../context/ToastContext';
import { tuitionService } from '../../api/services/tuitionService';

export const TuitionInstituteProfilePage: React.FC = () => {
  const { success, error: toastError } = useToast();
  const [instituteName, setInstituteName] = useState('');
  const [logoUrl, setLogoUrl] = useState('');
  const [address, setAddress] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [email, setEmail] = useState('');
  const [website, setWebsite] = useState('');
  const [receiptHeader, setReceiptHeader] = useState('');
  const [receiptFooter, setReceiptFooter] = useState('');
  const [authorizedSignatureText, setAuthorizedSignatureText] = useState('');
  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  const loadProfile = useCallback(async (signal?: AbortSignal) => {
    setIsLoading(true);
    setLoadError(null);
    try {
      const res = await tuitionService.getInstituteProfile(signal);
      if (res.success && res.data) {
        setInstituteName(res.data.instituteName ?? '');
        setLogoUrl(res.data.logoUrl ?? '');
        setAddress(res.data.address ?? '');
        setPhoneNumber(res.data.phoneNumber ?? '');
        setEmail(res.data.email ?? '');
        setWebsite(res.data.website ?? '');
        setReceiptHeader(res.data.receiptHeader ?? '');
        setReceiptFooter(res.data.receiptFooter ?? '');
        setAuthorizedSignatureText(res.data.authorizedSignatureText ?? '');
      }
    } catch (err: unknown) {
      if ((err as { isCanceled?: boolean })?.isCanceled) return;
      setLoadError(err instanceof Error ? err.message : 'Unable to load institute profile.');
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    const c = new AbortController();
    void loadProfile(c.signal);
    return () => c.abort();
  }, [loadProfile]);

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    try {
      const res = await tuitionService.saveInstituteProfile({
        instituteName,
        logoUrl: logoUrl || null,
        address: address || null,
        phoneNumber: phoneNumber || null,
        email: email || null,
        website: website || null,
        receiptHeader: receiptHeader || null,
        receiptFooter: receiptFooter || null,
        authorizedSignatureText: authorizedSignatureText || null,
      });
      if (!res.success) throw new Error(res.message || 'Could not save institute profile.');
      success('Institute profile saved', 'Receipt details updated.');
    } catch (err) {
      toastError('Save failed', err instanceof Error ? err.message : 'Could not save institute profile.');
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="space-y-6 max-w-3xl">
      <div>
        <h1 className="text-2xl font-bold text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
          <Building2 className="w-6 h-6 text-blue-600" />
          Institute Profile &amp; Receipt Settings
        </h1>
        <p className="text-sm text-slate-500 mt-1">Configure institute branding, contact details, and header/footer text printed on PDF fee receipts.</p>
      </div>

      {loadError ? (
        <ErrorState title="Unable to load profile" message={loadError} onRetry={() => void loadProfile()} />
      ) : isLoading ? (
        <Card className="p-8 text-center text-sm text-slate-500">Loading institute profile...</Card>
      ) : (
        <Card title="Tuition Centre Details">
          <form onSubmit={handleSave} className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <Input label="Institute Name" value={instituteName} onChange={(e) => setInstituteName(e.target.value)} required />
            <Input label="Phone Number" value={phoneNumber} onChange={(e) => setPhoneNumber(e.target.value)} />
            <Input label="Email" type="email" value={email} onChange={(e) => setEmail(e.target.value)} />
            <Input label="Website" value={website} onChange={(e) => setWebsite(e.target.value)} />
            <div className="sm:col-span-2">
              <Input label="Address" value={address} onChange={(e) => setAddress(e.target.value)} />
            </div>
            <Input label="Logo URL (Optional)" value={logoUrl} onChange={(e) => setLogoUrl(e.target.value)} />
            <Input label="Authorized Signature Label" value={authorizedSignatureText} onChange={(e) => setAuthorizedSignatureText(e.target.value)} />
            <Input label="Receipt Header" value={receiptHeader} onChange={(e) => setReceiptHeader(e.target.value)} />
            <Input label="Receipt Footer" value={receiptFooter} onChange={(e) => setReceiptFooter(e.target.value)} />
            <div className="sm:col-span-2 flex justify-end pt-2">
              <Button type="submit" variant="primary" leftIcon={<Save className="w-4 h-4" />} disabled={saving}>
                {saving ? 'Saving...' : 'Save Institute Profile'}
              </Button>
            </div>
          </form>
        </Card>
      )}
    </div>
  );
};

export default TuitionInstituteProfilePage;
