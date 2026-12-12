import React, { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { Layers, Search, AlertTriangle, TrendingUp, DollarSign, FileClock } from 'lucide-react';
import { Card } from '../components/common/Card';
import { Button } from '../components/common/Button';
import { Input } from '../components/common/Input';
import { Badge } from '../components/common/Badge';
import { ErrorState } from '../components/feedback/ErrorState';
import {
  operationsProService,
  type ArApAgingSummary,
  type BalanceSheetSummary,
  type CrmFunnelSummary,
  type GlobalSearchHit,
  type ProfitAndLossSummary,
  type ReorderAlertItem,
  type StockValuationSummary,
} from '../api/services/operationsProService';

export const OperationsProHubPage: React.FC = () => {
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [alerts, setAlerts] = useState<ReorderAlertItem[]>([]);
  const [valuation, setValuation] = useState<StockValuationSummary | null>(null);
  const [funnel, setFunnel] = useState<CrmFunnelSummary | null>(null);
  const [pnl, setPnl] = useState<ProfitAndLossSummary | null>(null);
  const [bs, setBs] = useState<BalanceSheetSummary | null>(null);
  const [aging, setAging] = useState<ArApAgingSummary | null>(null);
  const [expiringDocs, setExpiringDocs] = useState<Array<{ documentId: string; title: string; fileName: string; expiryDate: string }>>([]);

  const [query, setQuery] = useState('');
  const [searchHits, setSearchHits] = useState<GlobalSearchHit[]>([]);

  const loadAll = useCallback(async () => {
    setLoading(true);
    setLoadError(null);
    try {
      const [aRes, vRes, fRes, pRes, bRes, agRes, dRes] = await Promise.all([
        operationsProService.getReorderAlerts(),
        operationsProService.getStockValuation(),
        operationsProService.getCrmFunnel(),
        operationsProService.getProfitAndLoss(),
        operationsProService.getBalanceSheet(),
        operationsProService.getArApAging(),
        operationsProService.getExpiringDocuments(30),
      ]);
      setAlerts(aRes.data ?? []);
      setValuation(vRes.data ?? null);
      setFunnel(fRes.data ?? null);
      setPnl(pRes.data ?? null);
      setBs(bRes.data ?? null);
      setAging(agRes.data ?? null);
      setExpiringDocs(dRes.data ?? []);
    } catch (err) {
      setLoadError(err instanceof Error ? err.message : 'Failed to load Operations Pro insights.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadAll();
  }, [loadAll]);

  const handleSearch = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!query.trim()) return;
    const res = await operationsProService.globalSearch(query);
    setSearchHits(res.data ?? []);
  };

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold tracking-tight text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
          <Layers className="w-6 h-6 text-blue-600" />
          Operations Pro Analytics &amp; Global Search
        </h1>
        <p className="text-sm text-slate-500 dark:text-slate-400 mt-1">
          Cross-module search, inventory valuation &amp; reorder alerts, CRM pipeline forecast, P&amp;L / Balance Sheet, and document expiry alerts.
        </p>
      </div>

      <Card title="Global Organization Search">
        <form onSubmit={handleSearch} className="flex gap-2">
          <Input placeholder="Search customers, students, SKUs, leads, projects, or documents..." value={query} onChange={(e) => setQuery(e.target.value)} />
          <Button type="submit" variant="primary" leftIcon={<Search className="w-4 h-4" />}>Search</Button>
        </form>
        {searchHits.length > 0 && (
          <div className="mt-3 space-y-2">
            {searchHits.map((h, idx) => (
              <Link key={`${h.module}-${idx}`} to={h.linkPath} className="block p-2.5 rounded-xl border border-slate-200 dark:border-slate-800 hover:bg-slate-50 dark:hover:bg-slate-800/50 text-xs flex items-center justify-between">
                <span><Badge variant="brand">{h.module}</Badge> <strong className="ml-2">{h.title}</strong></span>
                <span className="text-slate-400">{h.subtitle}</span>
              </Link>
            ))}
          </div>
        )}
      </Card>

      {loading ? (
        <Card className="p-8 text-center text-sm text-slate-500">Loading cross-module analytics...</Card>
      ) : loadError ? (
        <ErrorState message={loadError} onRetry={loadAll} />
      ) : (
        <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
          <Card title="Inventory Valuation & Reorder Alerts">
            <p className="text-sm font-semibold mb-2 flex items-center gap-1.5">
              <AlertTriangle className="w-4 h-4 text-amber-500" />
              Total Valuation: {valuation?.grandTotalValue.toFixed(2) ?? '0.00'} • Low Stock Alerts: {alerts.length}
            </p>
            <div className="space-y-1.5 text-xs">
              {alerts.slice(0, 5).map((a) => (
                <div key={a.productId} className="p-2 rounded-lg bg-amber-50/70 dark:bg-amber-900/20 flex justify-between">
                  <span>{a.sku} — {a.name}</span>
                  <span>On hand: {a.totalOnHand} / Reorder: {a.reorderLevel}</span>
                </div>
              ))}
            </div>
          </Card>

          <Card title="CRM Pipeline & Forecast">
            <p className="text-sm font-semibold mb-2 flex items-center gap-1.5">
              <TrendingUp className="w-4 h-4 text-emerald-500" />
              Pipeline: {funnel?.pipelineValue.toFixed(2) ?? '0.00'} • Weighted Forecast: {funnel?.weightedForecast.toFixed(2) ?? '0.00'}
            </p>
            <div className="space-y-1.5 text-xs">
              {funnel?.stages.map((s) => (
                <div key={s.stage} className="p-2 rounded-lg border border-slate-200 dark:border-slate-800 flex justify-between">
                  <span>{s.stage} ({s.dealCount})</span>
                  <span>{s.totalValue.toFixed(2)}</span>
                </div>
              ))}
            </div>
          </Card>

          <Card title="Financial Statements & AR/AP Aging">
            <div className="grid grid-cols-3 gap-3 text-xs">
              <div className="p-2.5 rounded-xl bg-slate-50 dark:bg-slate-800/50">
                <p className="text-slate-500 flex items-center gap-1"><DollarSign className="w-3.5 h-3.5" /> Net Profit</p>
                <p className="font-bold text-sm mt-1">{pnl?.netProfit.toFixed(2) ?? '0.00'}</p>
              </div>
              <div className="p-2.5 rounded-xl bg-slate-50 dark:bg-slate-800/50">
                <p className="text-slate-500">Total Assets</p>
                <p className="font-bold text-sm mt-1">{bs?.totalAssets.toFixed(2) ?? '0.00'}</p>
              </div>
              <div className="p-2.5 rounded-xl bg-slate-50 dark:bg-slate-800/50">
                <p className="text-slate-500">AR / AP Net</p>
                <p className="font-bold text-sm mt-1">{aging?.netPosition.toFixed(2) ?? '0.00'}</p>
              </div>
            </div>
          </Card>

          <Card title="Expiring Documents (Next 30 Days)">
            <p className="text-xs text-slate-500 mb-2 flex items-center gap-1.5"><FileClock className="w-4 h-4" /> {expiringDocs.length} document(s) nearing expiry</p>
            <div className="space-y-1.5 text-xs">
              {expiringDocs.slice(0, 5).map((d) => (
                <div key={d.documentId} className="p-2 rounded-lg border border-slate-200 dark:border-slate-800 flex justify-between">
                  <span>{d.title} ({d.fileName})</span>
                  <span className="text-amber-600">{d.expiryDate}</span>
                </div>
              ))}
            </div>
          </Card>
        </div>
      )}
    </div>
  );
};

export default OperationsProHubPage;