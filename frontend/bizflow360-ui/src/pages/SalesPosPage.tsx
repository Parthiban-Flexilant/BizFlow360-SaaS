import React, { useCallback, useEffect, useState } from 'react';
import { Receipt, Plus } from 'lucide-react';
import { Card } from '../components/common/Card';
import { Button } from '../components/common/Button';
import { Input } from '../components/common/Input';
import { Badge } from '../components/common/Badge';
import { Modal } from '../components/common/Modal';
import { ErrorState } from '../components/feedback/ErrorState';
import { useToast } from '../context/ToastContext';
import { coreSaasService, type BranchItem } from '../api/services/coreSaasService';
import {
  operationsService,
  type ProductItem,
  type SalesCustomerItem,
  type SalesInvoiceItem,
  type WarehouseItem,
} from '../api/services/operationsService';

export const SalesPosPage: React.FC = () => {
  const { success, error: showError } = useToast();
  const [customers, setCustomers] = useState<SalesCustomerItem[]>([]);
  const [invoices, setInvoices] = useState<SalesInvoiceItem[]>([]);
  const [branches, setBranches] = useState<BranchItem[]>([]);
  const [warehouses, setWarehouses] = useState<WarehouseItem[]>([]);
  const [products, setProducts] = useState<ProductItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  const [custModal, setCustModal] = useState(false);
  const [custName, setCustName] = useState('');
  const [custCode, setCustCode] = useState('');
  const [custPhone, setCustPhone] = useState('');

  const [invModal, setInvModal] = useState(false);
  const [custId, setCustId] = useState('');
  const [whId, setWhId] = useState('');
  const [prodId, setProdId] = useState('');
  const [qty, setQty] = useState('1');
  const [paidNow, setPaidNow] = useState('0');

  const loadData = useCallback(async () => {
    setLoading(true);
    setLoadError(null);
    try {
      const [cRes, iRes, bRes, wRes, pRes] = await Promise.all([
        operationsService.getSalesCustomers(),
        operationsService.getSalesInvoices(),
        coreSaasService.getBranches(),
        operationsService.getWarehouses(),
        operationsService.getProducts(),
      ]);
      const custs = cRes.data ?? [];
      setCustomers(custs);
      setInvoices(iRes.data ?? []);
      setBranches(bRes.data ?? []);
      const whs = wRes.data ?? [];
      setWarehouses(whs);
      const prods = pRes.data ?? [];
      setProducts(prods);
      if (custs.length > 0 && !custId) setCustId(custs[0].id);
      if (whs.length > 0 && !whId) setWhId(whs[0].id);
      if (prods.length > 0 && !prodId) setProdId(prods[0].id);
    } catch (err) {
      setLoadError(err instanceof Error ? err.message : 'Failed to load sales data.');
    } finally {
      setLoading(false);
    }
  }, [custId, whId, prodId]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  const handleCreateCustomer = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      await operationsService.createSalesCustomer({ name: custName, code: custCode, phone: custPhone || undefined, creditLimit: 0 });
      success('Customer added', `${custName} created.`);
      setCustModal(false);
      setCustName('');
      setCustCode('');
      await loadData();
    } catch (err) {
      showError('Save failed', err instanceof Error ? err.message : 'Could not create customer.');
    }
  };

  const handleCreateInvoice = async (e: React.FormEvent) => {
    e.preventDefault();
    if (branches.length === 0) return;
    const prod = products.find((p) => p.id === prodId);
    try {
      const today = new Date().toISOString().slice(0, 10);
      await operationsService.createSalesInvoice({
        branchId: branches[0].id,
        warehouseId: whId,
        customerId: custId,
        invoiceDate: today,
        dueDate: today,
        isPosSale: true,
        immediatePaymentAmount: Number(paidNow),
        paymentMethod: 'UPI',
        items: [{ productId: prodId, quantity: Number(qty), unitPrice: prod?.sellingPrice ?? 0, discountAmount: 0, taxRate: prod?.taxRate ?? 0 }],
      });
      success('Invoice issued', 'Stock deducted and invoice recorded.');
      setInvModal(false);
      await loadData();
    } catch (err) {
      showError('Invoice failed', err instanceof Error ? err.message : 'Could not issue sales invoice.');
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold tracking-tight text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
            <Receipt className="w-6 h-6 text-blue-600" />
            Sales &amp; POS
          </h1>
          <p className="text-sm text-slate-500 mt-1">Issue retail/POS invoices with automatic inventory deduction and payment collection.</p>
        </div>
        <div className="flex gap-2">
          <Button variant="outline" leftIcon={<Plus className="w-4 h-4" />} onClick={() => setCustModal(true)}>Add Customer</Button>
          <Button variant="primary" leftIcon={<Plus className="w-4 h-4" />} onClick={() => setInvModal(true)}>New POS Invoice</Button>
        </div>
      </div>

      {loading ? (
        <Card className="p-8 text-center text-sm text-slate-500">Loading sales...</Card>
      ) : loadError ? (
        <ErrorState message={loadError} onRetry={loadData} />
      ) : (
        <Card title="Sales Invoices">
          <div className="space-y-2 text-sm">
            {invoices.map((inv) => (
              <div key={inv.id} className="p-3 rounded-xl border border-slate-200 dark:border-slate-800 flex flex-wrap items-center justify-between gap-3">
                <div>
                  <span className="font-semibold">{inv.invoiceNumber}</span>
                  <span className="text-xs text-slate-500 ml-2">Date: {inv.invoiceDate} • Paid {inv.paidAmount.toFixed(2)} / {inv.grandTotal.toFixed(2)}</span>
                </div>
                <div className="flex items-center gap-2">
                  <Badge variant={inv.status === 'Paid' ? 'success' : 'warning'}>{inv.status}</Badge>
                  {inv.status !== 'Paid' && (
                    <Button size="sm" variant="outline" onClick={async () => {
                      await operationsService.recordSalesPayment(inv.id, {
                        paymentDate: new Date().toISOString().slice(0, 10),
                        amount: inv.grandTotal - inv.paidAmount,
                        paymentMethod: 'Cash',
                      });
                      await loadData();
                    }}>Collect Balance</Button>
                  )}
                </div>
              </div>
            ))}
          </div>
        </Card>
      )}

      <Modal isOpen={custModal} onClose={() => setCustModal(false)} title="Add Sales Customer">
        <form onSubmit={handleCreateCustomer} className="space-y-3">
          <Input label="Customer Name" value={custName} onChange={(e) => setCustName(e.target.value)} required />
          <Input label="Code" value={custCode} onChange={(e) => setCustCode(e.target.value.toUpperCase())} required />
          <Input label="Phone" value={custPhone} onChange={(e) => setCustPhone(e.target.value)} />
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setCustModal(false)}>Cancel</Button>
            <Button type="submit" variant="primary">Save Customer</Button>
          </div>
        </form>
      </Modal>

      <Modal isOpen={invModal} onClose={() => setInvModal(false)} title="New POS / Sales Invoice">
        <form onSubmit={handleCreateInvoice} className="space-y-3">
          <div>
            <label className="block text-xs font-medium mb-1">Customer</label>
            <select value={custId} onChange={(e) => setCustId(e.target.value)} className="w-full rounded-xl border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-2 text-sm">
              {customers.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
            </select>
          </div>
          <div>
            <label className="block text-xs font-medium mb-1">Warehouse</label>
            <select value={whId} onChange={(e) => setWhId(e.target.value)} className="w-full rounded-xl border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-2 text-sm">
              {warehouses.map((w) => <option key={w.id} value={w.id}>{w.name}</option>)}
            </select>
          </div>
          <div>
            <label className="block text-xs font-medium mb-1">Product</label>
            <select value={prodId} onChange={(e) => setProdId(e.target.value)} className="w-full rounded-xl border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-2 text-sm">
              {products.map((p) => <option key={p.id} value={p.id}>{p.sku} — {p.name} ({p.sellingPrice})</option>)}
            </select>
          </div>
          <div className="grid grid-cols-2 gap-2">
            <Input label="Quantity" type="number" step="0.01" value={qty} onChange={(e) => setQty(e.target.value)} required />
            <Input label="Immediate Payment" type="number" step="0.01" value={paidNow} onChange={(e) => setPaidNow(e.target.value)} />
          </div>
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setInvModal(false)}>Cancel</Button>
            <Button type="submit" variant="primary">Issue Invoice</Button>
          </div>
        </form>
      </Modal>
    </div>
  );
};

export default SalesPosPage;
