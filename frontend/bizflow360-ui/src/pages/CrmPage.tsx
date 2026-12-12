import React, { useCallback, useEffect, useState } from 'react';
import { Briefcase, Plus, UserPlus } from 'lucide-react';
import { Card } from '../components/common/Card';
import { Button } from '../components/common/Button';
import { Input } from '../components/common/Input';
import { Badge } from '../components/common/Badge';
import { Modal } from '../components/common/Modal';
import { ErrorState } from '../components/feedback/ErrorState';
import { useToast } from '../context/ToastContext';
import { operationsService, type CrmLeadItem } from '../api/services/operationsService';

export const CrmPage: React.FC = () => {
  const { success, error: showError } = useToast();
  const [leads, setLeads] = useState<CrmLeadItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [modalOpen, setModalOpen] = useState(false);
  const [name, setName] = useState('');
  const [company, setCompany] = useState('');
  const [phone, setPhone] = useState('');
  const [source, setSource] = useState('Website');
  const [value, setValue] = useState('1000');

  const loadData = useCallback(async () => {
    setLoading(true);
    setLoadError(null);
    try {
      const res = await operationsService.getLeads();
      setLeads(res.data ?? []);
    } catch (err) {
      setLoadError(err instanceof Error ? err.message : 'Failed to load leads.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadData();
  }, [loadData]);

  const handleCreate = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      await operationsService.createLead({ name, company: company || undefined, phone: phone || undefined, source, estimatedValue: Number(value) });
      success('Lead added', `${name} added to pipeline.`);
      setModalOpen(false);
      setName('');
      await loadData();
    } catch (err) {
      showError('Save failed', err instanceof Error ? err.message : 'Could not add lead.');
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold tracking-tight text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
            <Briefcase className="w-6 h-6 text-blue-600" />
            CRM &amp; Sales Pipeline
          </h1>
          <p className="text-sm text-slate-500 mt-1">Track leads, pipeline stages, and convert won opportunities into Sales customers.</p>
        </div>
        <Button variant="primary" leftIcon={<Plus className="w-4 h-4" />} onClick={() => setModalOpen(true)}>Add Lead</Button>
      </div>

      {loading ? (
        <Card className="p-8 text-center text-sm text-slate-500">Loading leads...</Card>
      ) : loadError ? (
        <ErrorState message={loadError} onRetry={loadData} />
      ) : (
        <Card title="Active Leads">
          <div className="space-y-2 text-sm">
            {leads.map((lead) => (
              <div key={lead.id} className="p-3 rounded-xl border border-slate-200 dark:border-slate-800 flex flex-wrap items-center justify-between gap-3">
                <div>
                  <div className="flex items-center gap-2">
                    <span className="font-semibold">{lead.name}</span>
                    <Badge variant={lead.stage === 'Won' ? 'success' : 'neutral'}>{lead.stage}</Badge>
                  </div>
                  <p className="text-xs text-slate-500">{lead.leadNumber} • {lead.company ?? 'Individual'} • Est: {lead.estimatedValue.toFixed(2)}</p>
                </div>
                {!lead.convertedCustomerId && (
                  <Button size="sm" variant="outline" leftIcon={<UserPlus className="w-3.5 h-3.5" />} onClick={async () => {
                    await operationsService.convertLead(lead.id);
                    success('Converted', `${lead.name} converted to Sales Customer.`);
                    await loadData();
                  }}>Convert to Customer</Button>
                )}
              </div>
            ))}
          </div>
        </Card>
      )}

      <Modal isOpen={modalOpen} onClose={() => setModalOpen(false)} title="Add CRM Lead">
        <form onSubmit={handleCreate} className="space-y-3">
          <Input label="Lead Name" value={name} onChange={(e) => setName(e.target.value)} required />
          <Input label="Company" value={company} onChange={(e) => setCompany(e.target.value)} />
          <Input label="Phone" value={phone} onChange={(e) => setPhone(e.target.value)} />
          <div className="grid grid-cols-2 gap-2">
            <Input label="Source" value={source} onChange={(e) => setSource(e.target.value)} />
            <Input label="Est. Value" type="number" step="0.01" value={value} onChange={(e) => setValue(e.target.value)} />
          </div>
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setModalOpen(false)}>Cancel</Button>
            <Button type="submit" variant="primary">Save Lead</Button>
          </div>
        </form>
      </Modal>
    </div>
  );
};

export default CrmPage;
