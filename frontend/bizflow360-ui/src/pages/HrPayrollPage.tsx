import React, { useCallback, useEffect, useState } from 'react';
import { UserCheck, Plus, CheckCircle2 } from 'lucide-react';
import { Card } from '../components/common/Card';
import { Button } from '../components/common/Button';
import { Input } from '../components/common/Input';
import { Badge } from '../components/common/Badge';
import { Modal } from '../components/common/Modal';
import { ErrorState } from '../components/feedback/ErrorState';
import { useToast } from '../context/ToastContext';
import { coreSaasService, type BranchItem } from '../api/services/coreSaasService';
import { operationsService, type EmployeeItem, type PayrollRunItem } from '../api/services/operationsService';

export const HrPayrollPage: React.FC = () => {
  const { success, error: showError } = useToast();
  const [employees, setEmployees] = useState<EmployeeItem[]>([]);
  const [payrollRuns, setPayrollRuns] = useState<PayrollRunItem[]>([]);
  const [branches, setBranches] = useState<BranchItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  const [empModal, setEmpModal] = useState(false);
  const [code, setCode] = useState('');
  const [fullName, setFullName] = useState('');
  const [baseSalary, setBaseSalary] = useState('2500');
  const [allowances, setAllowances] = useState('300');
  const [deductions, setDeductions] = useState('150');

  const loadData = useCallback(async () => {
    setLoading(true);
    setLoadError(null);
    try {
      const [eRes, pRes, bRes] = await Promise.all([
        operationsService.getEmployees(),
        operationsService.getPayrollRuns(),
        coreSaasService.getBranches(),
      ]);
      setEmployees(eRes.data ?? []);
      setPayrollRuns(pRes.data ?? []);
      setBranches(bRes.data ?? []);
    } catch (err) {
      setLoadError(err instanceof Error ? err.message : 'Failed to load HR & Payroll.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadData();
  }, [loadData]);

  const handleCreateEmployee = async (e: React.FormEvent) => {
    e.preventDefault();
    if (branches.length === 0) return;
    try {
      await operationsService.createEmployee({
        branchId: branches[0].id,
        employeeCode: code,
        fullName,
        joinDate: new Date().toISOString().slice(0, 10),
        baseSalary: Number(baseSalary),
        allowances: Number(allowances),
        deductions: Number(deductions),
      });
      success('Employee added', `${fullName} onboarded.`);
      setEmpModal(false);
      setCode('');
      setFullName('');
      await loadData();
    } catch (err) {
      showError('Save failed', err instanceof Error ? err.message : 'Could not add employee.');
    }
  };

  const handleGeneratePayroll = async () => {
    const now = new Date();
    try {
      await operationsService.generatePayroll(now.getUTCFullYear(), now.getUTCMonth() + 1);
      success('Payroll generated', 'Draft payroll run created for active employees.');
      await loadData();
    } catch (err) {
      showError('Generation failed', err instanceof Error ? err.message : 'Could not generate payroll.');
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold tracking-tight text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
            <UserCheck className="w-6 h-6 text-blue-600" />
            HR &amp; Payroll
          </h1>
          <p className="text-sm text-slate-500 mt-1">Manage employees, compensation structures, and payroll runs integrated with Accounting.</p>
        </div>
        <div className="flex gap-2">
          <Button variant="outline" onClick={handleGeneratePayroll}>Run Monthly Payroll</Button>
          <Button variant="primary" leftIcon={<Plus className="w-4 h-4" />} onClick={() => setEmpModal(true)}>Add Employee</Button>
        </div>
      </div>

      {loading ? (
        <Card className="p-8 text-center text-sm text-slate-500">Loading HR &amp; Payroll...</Card>
      ) : loadError ? (
        <ErrorState message={loadError} onRetry={loadData} />
      ) : (
        <div className="space-y-6">
          <Card title="Employees">
            <div className="space-y-2 text-sm">
              {employees.map((e) => (
                <div key={e.id} className="p-3 rounded-xl border border-slate-200 dark:border-slate-800 flex items-center justify-between">
                  <div>
                    <span className="font-semibold">{e.fullName}</span>
                    <span className="font-mono text-xs text-slate-500 ml-2">{e.employeeCode}</span>
                  </div>
                  <span className="text-xs font-medium">Net: {(e.baseSalary + e.allowances - e.deductions).toFixed(2)}</span>
                </div>
              ))}
            </div>
          </Card>

          <Card title="Payroll Runs">
            <div className="space-y-2 text-sm">
              {payrollRuns.map((run) => (
                <div key={run.id} className="p-3 rounded-xl border border-slate-200 dark:border-slate-800 flex items-center justify-between gap-3">
                  <div>
                    <div className="flex items-center gap-2">
                      <span className="font-semibold">{run.runNumber}</span>
                      <Badge variant={run.status === 'Approved' ? 'success' : 'warning'}>{run.status}</Badge>
                    </div>
                    <p className="text-xs text-slate-500">Slips: {run.payslipCount} • Net Payout: {run.totalNet.toFixed(2)}</p>
                  </div>
                  {run.status === 'Draft' && (
                    <Button size="sm" variant="primary" leftIcon={<CheckCircle2 className="w-3.5 h-3.5" />} onClick={async () => {
                      await operationsService.approvePayroll(run.id);
                      success('Payroll approved', 'Balanced journal entry posted to Accounting.');
                      await loadData();
                    }}>Approve &amp; Post</Button>
                  )}
                </div>
              ))}
            </div>
          </Card>
        </div>
      )}

      <Modal isOpen={empModal} onClose={() => setEmpModal(false)} title="Add Employee">
        <form onSubmit={handleCreateEmployee} className="space-y-3">
          <Input label="Employee Code" value={code} onChange={(e) => setCode(e.target.value.toUpperCase())} required />
          <Input label="Full Name" value={fullName} onChange={(e) => setFullName(e.target.value)} required />
          <div className="grid grid-cols-3 gap-2">
            <Input label="Base Salary" type="number" step="0.01" value={baseSalary} onChange={(e) => setBaseSalary(e.target.value)} required />
            <Input label="Allowances" type="number" step="0.01" value={allowances} onChange={(e) => setAllowances(e.target.value)} />
            <Input label="Deductions" type="number" step="0.01" value={deductions} onChange={(e) => setDeductions(e.target.value)} />
          </div>
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setEmpModal(false)}>Cancel</Button>
            <Button type="submit" variant="primary">Save Employee</Button>
          </div>
        </form>
      </Modal>
    </div>
  );
};

export default HrPayrollPage;
