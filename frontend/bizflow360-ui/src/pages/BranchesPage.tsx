import React, { useCallback, useEffect, useState } from 'react';
import { GitBranch, Plus, Search, Star, Power, Edit2 } from 'lucide-react';
import { Button } from '../components/common/Button';
import { Card } from '../components/common/Card';
import { Input } from '../components/common/Input';
import { Badge } from '../components/common/Badge';
import { Modal } from '../components/common/Modal';
import { EmptyState } from '../components/feedback/EmptyState';
import { ErrorState } from '../components/feedback/ErrorState';
import { useAuth } from '../context/AuthContext';
import { useToast } from '../context/ToastContext';
import { coreSaasService, type BranchItem } from '../api/services/coreSaasService';

export const BranchesPage: React.FC = () => {
  const { activeOrganization } = useAuth();
  const { success, error: showError } = useToast();

  const [branches, setBranches] = useState<BranchItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [search, setSearch] = useState('');
  const [includeInactive, setIncludeInactive] = useState(false);

  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<BranchItem | null>(null);
  const [name, setName] = useState('');
  const [branchCode, setBranchCode] = useState('');
  const [address, setAddress] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [email, setEmail] = useState('');
  const [isMainBranch, setIsMainBranch] = useState(false);
  const [saving, setSaving] = useState(false);

  const loadBranches = useCallback(async () => {
    setLoading(true);
    setLoadError(null);
    try {
      const res = await coreSaasService.getBranches(search, includeInactive);
      setBranches(res.data ?? []);
    } catch (err) {
      setLoadError(err instanceof Error ? err.message : 'Failed to load branches.');
    } finally {
      setLoading(false);
    }
  }, [search, includeInactive]);

  useEffect(() => {
    loadBranches();
  }, [loadBranches]);

  const openCreate = () => {
    setEditing(null);
    setName('');
    setBranchCode('');
    setAddress('');
    setPhoneNumber('');
    setEmail('');
    setIsMainBranch(false);
    setModalOpen(true);
  };

  const openEdit = (branch: BranchItem) => {
    setEditing(branch);
    setName(branch.name);
    setBranchCode(branch.branchCode);
    setAddress(branch.address ?? '');
    setPhoneNumber(branch.phoneNumber ?? '');
    setEmail(branch.email ?? '');
    setIsMainBranch(branch.isMainBranch);
    setModalOpen(true);
  };

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!name.trim() || !branchCode.trim()) {
      showError('Validation error', 'Branch name and code are required.');
      return;
    }

    setSaving(true);
    try {
      const payload = {
        name: name.trim(),
        branchCode: branchCode.trim(),
        isMainBranch,
        address: address.trim() || undefined,
        phoneNumber: phoneNumber.trim() || undefined,
        email: email.trim() || undefined,
      };
      if (editing) {
        await coreSaasService.updateBranch(editing.id, payload);
        success('Branch updated', `${payload.name} was updated.`);
      } else {
        await coreSaasService.createBranch(payload);
        success('Branch created', `${payload.name} (${payload.branchCode.toUpperCase()}) is ready.`);
      }
      setModalOpen(false);
      await loadBranches();
    } catch (err) {
      showError('Save failed', err instanceof Error ? err.message : 'Unable to save branch.');
    } finally {
      setSaving(false);
    }
  };

  const handleToggleStatus = async (branch: BranchItem) => {
    const active = branch.status === 'Active';
    try {
      await coreSaasService.setBranchStatus(branch.id, !active);
      success(active ? 'Branch deactivated' : 'Branch activated', `${branch.name} status updated.`);
      await loadBranches();
    } catch (err) {
      showError('Action failed', err instanceof Error ? err.message : 'Could not update branch status.');
    }
  };

  const handleSetMain = async (branch: BranchItem) => {
    try {
      await coreSaasService.setMainBranch(branch.id);
      success('Main branch updated', `${branch.name} is now the main headquarters.`);
      await loadBranches();
    } catch (err) {
      showError('Action failed', err instanceof Error ? err.message : 'Could not update main branch.');
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold tracking-tight text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
            <GitBranch className="w-6 h-6 text-blue-600" />
            Branches
          </h1>
          <p className="text-sm text-slate-500 dark:text-slate-400 mt-1">
            {activeOrganization
              ? `Manage physical locations and branches for ${activeOrganization.name}.`
              : 'Manage physical locations and branches scoped to your active workspace.'}
          </p>
        </div>
        <Button variant="primary" leftIcon={<Plus className="w-4 h-4" />} onClick={openCreate}>
          Add Branch
        </Button>
      </div>

      <Card className="bg-white dark:bg-slate-900 border-slate-200/90 dark:border-slate-800">
        <div className="flex flex-col sm:flex-row gap-3 sm:items-center justify-between mb-4">
          <div className="w-full sm:max-w-xs">
            <Input
              placeholder="Search branches by name or code..."
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              leftIcon={<Search className="w-4 h-4" />}
            />
          </div>
          <label className="inline-flex items-center gap-2 text-sm text-slate-600 dark:text-slate-300 cursor-pointer">
            <input
              type="checkbox"
              checked={includeInactive}
              onChange={(e) => setIncludeInactive(e.target.checked)}
              className="rounded border-slate-300"
            />
            Show inactive branches
          </label>
        </div>

        {loading ? (
          <p className="py-8 text-center text-sm text-slate-500">Loading branches...</p>
        ) : loadError ? (
          <ErrorState message={loadError} onRetry={loadBranches} />
        ) : branches.length === 0 ? (
          <EmptyState
            title="No branches found"
            description="Create a branch location to scope operations and stock."
            actionLabel="Add Branch"
            onAction={openCreate}
          />
        ) : (
          <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
            {branches.map((branch) => {
              const isActive = branch.status === 'Active';
              return (
                <div
                  key={branch.id}
                  className="p-4 rounded-xl border border-slate-200 dark:border-slate-800 flex flex-col justify-between gap-3"
                >
                  <div className="flex items-start justify-between gap-3">
                    <div>
                      <div className="flex items-center gap-2 flex-wrap">
                        <h3 className="font-semibold text-slate-900 dark:text-slate-100">{branch.name}</h3>
                        <Badge variant="neutral">{branch.branchCode}</Badge>
                        {branch.isMainBranch && <Badge variant="success">Main HQ</Badge>}
                        <Badge variant={isActive ? 'success' : 'warning'}>{branch.status}</Badge>
                      </div>
                      {branch.address && (
                        <p className="text-xs text-slate-500 mt-1">{branch.address}</p>
                      )}
                      {(branch.phoneNumber || branch.email) && (
                        <p className="text-xs text-slate-500 mt-0.5">
                          {[branch.phoneNumber, branch.email].filter(Boolean).join(' • ')}
                        </p>
                      )}
                    </div>
                  </div>
                  <div className="flex flex-wrap items-center gap-2 pt-2 border-t border-slate-100 dark:border-slate-800">
                    <Button size="sm" variant="outline" leftIcon={<Edit2 className="w-3.5 h-3.5" />} onClick={() => openEdit(branch)}>
                      Edit
                    </Button>
                    {!branch.isMainBranch && isActive && (
                      <Button size="sm" variant="outline" leftIcon={<Star className="w-3.5 h-3.5" />} onClick={() => handleSetMain(branch)}>
                        Set Main
                      </Button>
                    )}
                    {!branch.isMainBranch && (
                      <Button size="sm" variant="ghost" leftIcon={<Power className="w-3.5 h-3.5" />} onClick={() => handleToggleStatus(branch)}>
                        {isActive ? 'Deactivate' : 'Activate'}
                      </Button>
                    )}
                  </div>
                </div>
              );
            })}
          </div>
        )}
      </Card>

      <Modal
        isOpen={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Edit Branch' : 'Create Branch'}
      >
        <form onSubmit={handleSave} className="space-y-4">
          <Input label="Branch Name" value={name} onChange={(e) => setName(e.target.value)} required />
          <Input
            label="Branch Code"
            value={branchCode}
            onChange={(e) => setBranchCode(e.target.value.toUpperCase())}
            disabled={!!editing}
            required
          />
          <Input label="Address" value={address} onChange={(e) => setAddress(e.target.value)} />
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <Input label="Phone Number" value={phoneNumber} onChange={(e) => setPhoneNumber(e.target.value)} />
            <Input label="Email" type="email" value={email} onChange={(e) => setEmail(e.target.value)} />
          </div>
          {!editing && (
            <label className="inline-flex items-center gap-2 text-sm text-slate-700 dark:text-slate-300">
              <input
                type="checkbox"
                checked={isMainBranch}
                onChange={(e) => setIsMainBranch(e.target.checked)}
              />
              Set as Main Headquarters
            </label>
          )}
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setModalOpen(false)}>Cancel</Button>
            <Button type="submit" variant="primary" disabled={saving}>
              {saving ? 'Saving...' : editing ? 'Save Changes' : 'Create Branch'}
            </Button>
          </div>
        </form>
      </Modal>
    </div>
  );
};

export default BranchesPage;
