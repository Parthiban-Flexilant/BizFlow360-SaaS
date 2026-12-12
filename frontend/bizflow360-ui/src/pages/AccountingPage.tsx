import React, { useCallback, useEffect, useState } from 'react';
import { Landmark, Plus, RotateCcw } from 'lucide-react';
import { Card } from '../components/common/Card';
import { Button } from '../components/common/Button';
import { Input } from '../components/common/Input';
import { Badge } from '../components/common/Badge';
import { Modal } from '../components/common/Modal';
import { ErrorState } from '../components/feedback/ErrorState';
import { useToast } from '../context/ToastContext';
import {
  operationsService,
  type FinancialSummary,
  type JournalEntryItem,
  type LedgerAccountItem,
  type TrialBalanceRow,
} from '../api/services/operationsService';

export const AccountingPage: React.FC = () => {
  const { success, error: showError } = useToast();
  const [accounts, setAccounts] = useState<LedgerAccountItem[]>([]);
  const [journals, setJournals] = useState<JournalEntryItem[]>([]);
  const [trialBalance, setTrialBalance] = useState<TrialBalanceRow[]>([]);
  const [summary, setSummary] = useState<FinancialSummary | null>(null);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  const [jeModal, setJeModal] = useState(false);
  const [desc, setDesc] = useState('');
  const [debitAccId, setDebitAccId] = useState('');
  const [creditAccId, setCreditAccId] = useState('');
  const [amount, setAmount] = useState('100');

  const loadData = useCallback(async () => {
    setLoading(true);
    setLoadError(null);
    try {
      const [aRes, jRes, tRes, sRes] = await Promise.all([
        operationsService.getAccounts(),
        operationsService.getJournals(),
        operationsService.getTrialBalance(),
        operationsService.getFinancialSummary(),
      ]);
      const accs = aRes.data ?? [];
      setAccounts(accs);
      setJournals(jRes.data ?? []);
      setTrialBalance(tRes.data ?? []);
      setSummary(sRes.data ?? null);
      if (accs.length >= 2 && !debitAccId) {
        setDebitAccId(accs[0].id);
        setCreditAccId(accs[1].id);
      }
    } catch (err) {
      setLoadError(err instanceof Error ? err.message : 'Failed to load accounting data.');
    } finally {
      setLoading(false);
    }
  }, [debitAccId]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  const handlePostJournal = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      const val = Number(amount);
      await operationsService.postJournal({
        entryDate: new Date().toISOString().slice(0, 10),
        description: desc,
        lines: [
          { accountId: debitAccId, debitAmount: val, creditAmount: 0 },
          { accountId: creditAccId, debitAmount: 0, creditAmount: val },
        ],
      });
      success('Journal posted', 'Double-entry ledger updated.');
      setJeModal(false);
      setDesc('');
      await loadData();
    } catch (err) {
      showError('Posting failed', err instanceof Error ? err.message : 'Could not post journal entry.');
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold tracking-tight text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
            <Landmark className="w-6 h-6 text-blue-600" />
            Accounting &amp; Finance
          </h1>
          <p className="text-sm text-slate-500 mt-1">Double-entry Chart of Accounts, Journal Entries, Trial Balance, and Profit &amp; Loss summary.</p>
        </div>
        <Button variant="primary" leftIcon={<Plus className="w-4 h-4" />} onClick={() => setJeModal(true)}>Post Journal Entry</Button>
      </div>

      {loading ? (
        <Card className="p-8 text-center text-sm text-slate-500">Loading accounting...</Card>
      ) : loadError ? (
        <ErrorState message={loadError} onRetry={loadData} />
      ) : (
        <div className="space-y-6">
          {summary && (
            <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-6 gap-3">
              {[
                { label: 'Assets', val: summary.totalAssets },
                { label: 'Liabilities', val: summary.totalLiabilities },
                { label: 'Equity', val: summary.totalEquity },
                { label: 'Income', val: summary.totalIncome },
                { label: 'Expenses', val: summary.totalExpense },
                { label: 'Net Profit', val: summary.netProfit },
              ].map((kpi) => (
                <Card key={kpi.label} className="p-3">
                  <p className="text-xs text-slate-500">{kpi.label}</p>
                  <p className="text-lg font-bold mt-1">{kpi.val.toFixed(2)}</p>
                </Card>
              ))}
            </div>
          )}

          <Card title="Trial Balance">
            <div className="overflow-x-auto">
              <table className="w-full text-sm text-left">
                <thead>
                  <tr className="border-b border-slate-200 dark:border-slate-800 text-xs text-slate-500 uppercase">
                    <th className="py-2 pr-4">Code</th>
                    <th className="py-2 pr-4">Account</th>
                    <th className="py-2 pr-4">Type</th>
                    <th className="py-2 pr-4">Debit</th>
                    <th className="py-2">Credit</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100 dark:divide-slate-800">
                  {trialBalance.map((row) => (
                    <tr key={row.accountId}>
                      <td className="py-2 pr-4 font-mono text-xs">{row.code}</td>
                      <td className="py-2 pr-4 font-medium">{row.name}</td>
                      <td className="py-2 pr-4 text-xs">{row.accountType}</td>
                      <td className="py-2 pr-4">{row.debitBalance.toFixed(2)}</td>
                      <td className="py-2">{row.creditBalance.toFixed(2)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </Card>

          <Card title="Journal Entries">
            <div className="space-y-2 text-sm">
              {journals.map((j) => (
                <div key={j.id} className="p-3 rounded-xl border border-slate-200 dark:border-slate-800 flex items-center justify-between gap-3">
                  <div>
                    <div className="flex items-center gap-2">
                      <span className="font-semibold">{j.entryNumber}</span>
                      <Badge variant={j.status === 'Posted' ? 'success' : 'warning'}>{j.status}</Badge>
                    </div>
                    <p className="text-xs text-slate-500">{j.entryDate} • {j.description} • Dr/Cr: {j.totalDebit.toFixed(2)}</p>
                  </div>
                  {j.status === 'Posted' && (
                    <Button size="sm" variant="outline" leftIcon={<RotateCcw className="w-3.5 h-3.5" />} onClick={async () => {
                      await operationsService.reverseJournal(j.id);
                      await loadData();
                    }}>Reverse</Button>
                  )}
                </div>
              ))}
            </div>
          </Card>
        </div>
      )}

      <Modal isOpen={jeModal} onClose={() => setJeModal(false)} title="Post Balanced Journal Entry">
        <form onSubmit={handlePostJournal} className="space-y-3">
          <Input label="Description" value={desc} onChange={(e) => setDesc(e.target.value)} required />
          <div>
            <label className="block text-xs font-medium mb-1">Debit Account</label>
            <select value={debitAccId} onChange={(e) => setDebitAccId(e.target.value)} className="w-full rounded-xl border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-2 text-sm">
              {accounts.map((a) => <option key={a.id} value={a.id}>{a.code} — {a.name}</option>)}
            </select>
          </div>
          <div>
            <label className="block text-xs font-medium mb-1">Credit Account</label>
            <select value={creditAccId} onChange={(e) => setCreditAccId(e.target.value)} className="w-full rounded-xl border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-2 text-sm">
              {accounts.map((a) => <option key={a.id} value={a.id}>{a.code} — {a.name}</option>)}
            </select>
          </div>
          <Input label="Amount" type="number" step="0.01" value={amount} onChange={(e) => setAmount(e.target.value)} required />
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setJeModal(false)}>Cancel</Button>
            <Button type="submit" variant="primary">Post Entry</Button>
          </div>
        </form>
      </Modal>
    </div>
  );
};

export default AccountingPage;
