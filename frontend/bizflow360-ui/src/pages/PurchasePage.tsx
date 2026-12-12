import React, { useCallback, useEffect, useState } from 'react';
import { Truck, Plus, CheckCircle2 } from 'lucide-react';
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
  type PurchaseBill,
  type PurchaseOrder,
  type SupplierItem,
  type WarehouseItem,
} from '../api/services/operationsService';

export const PurchasePage: React.FC = () => {
  const { success, error: showError } = useToast();
  const [suppliers, setSuppliers] = useState<SupplierItem[]>([]);
  const [orders, setOrders] = useState<PurchaseOrder[]>([]);
  const [bills, setBills] = useState<PurchaseBill[]>([]);
  const [branches, setBranches] = useState<BranchItem[]>([]);
  const [warehouses, setWarehouses] = useState<WarehouseItem[]>([]);
  const [products, setProducts] = useState<ProductItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  const [supModal, setSupModal] = useState(false);
  const [supName, setSupName] = useState('');
  const [supCode, setSupCode] = useState('');
  const [supPhone, setSupPhone] = useState('');

  const [poModal, setPoModal] = useState(false);
  const [poSupId, setPoSupId] = useState('');
  const [poWhId, setPoWhId] = useState('');
  const [poProdId, setPoProdId] = useState('');
  const [poQty, setPoQty] = useState('10');
  const [poCost, setPoCost] = useState('100');

  const loadData = useCallback(async () => {
    setLoading(true);
    setLoadError(null);
    try {
      const [sRes, oRes, bRes, brRes, wRes, pRes] = await Promise.all([
        operationsService.getSuppliers(),
        operationsService.getPurchaseOrders(),
        operationsService.getBills(),
        coreSaasService.getBranches(),
        operationsService.getWarehouses(),
        operationsService.getProducts(),
      ]);
      const sups = sRes.data ?? [];
      setSuppliers(sups);
      setOrders(oRes.data ?? []);
      setBills(bRes.data ?? []);
      setBranches(brRes.data ?? []);
      const whs = wRes.data ?? [];
      setWarehouses(whs);
      const prods = pRes.data ?? [];
      setProducts(prods);
      if (sups.length > 0 && !poSupId) setPoSupId(sups[0].id);
      if (whs.length > 0 && !poWhId) setPoWhId(whs[0].id);
      if (prods.length > 0 && !poProdId) setPoProdId(prods[0].id);
    } catch (err) {
      setLoadError(err instanceof Error ? err.message : 'Failed to load purchasing data.');
    } finally {
      setLoading(false);
    }
  }, [poSupId, poWhId, poProdId]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  const handleCreateSupplier = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      await operationsService.createSupplier({ name: supName, code: supCode, phone: supPhone || undefined });
      success('Supplier created', `${supName} added.`);
      setSupModal(false);
      setSupName('');
      setSupCode('');
      await loadData();
    } catch (err) {
      showError('Save failed', err instanceof Error ? err.message : 'Could not create supplier.');
    }
  };

  const handleCreatePo = async (e: React.FormEvent) => {
    e.preventDefault();
    if (branches.length === 0) return;
    try {
      await operationsService.createPurchaseOrder({
        branchId: branches[0].id,
        warehouseId: poWhId,
        supplierId: poSupId,
        orderDate: new Date().toISOString().slice(0, 10),
        items: [{ productId: poProdId, orderedQty: Number(poQty), unitCost: Number(poCost), taxRate: 18 }],
      });
      success('Purchase Order created', 'Draft purchase order ready for approval.');
      setPoModal(false);
      await loadData();
    } catch (err) {
      showError('Save failed', err instanceof Error ? err.message : 'Could not create PO.');
    }
  };

  const handleReceiveFull = async (po: PurchaseOrder) => {
    try {
      await operationsService.receiveGoods(po.id, {
        receivedDate: new Date().toISOString().slice(0, 10),
        generateBill: true,
        items: po.items
          .filter((i) => i.orderedQty > i.receivedQty)
          .map((i) => ({ purchaseOrderItemId: i.id, receivedQty: i.orderedQty - i.receivedQty, rejectedQty: 0 })),
      });
      success('Goods received', 'Stock ledger and purchase bill updated.');
      await loadData();
    } catch (err) {
      showError('Receipt failed', err instanceof Error ? err.message : 'Could not receive goods.');
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold tracking-tight text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
            <Truck className="w-6 h-6 text-blue-600" />
            Purchase &amp; Suppliers
          </h1>
          <p className="text-sm text-slate-500 mt-1">Manage suppliers, purchase orders, goods receipts, and supplier bills.</p>
        </div>
        <div className="flex gap-2">
          <Button variant="outline" leftIcon={<Plus className="w-4 h-4" />} onClick={() => setSupModal(true)}>Add Supplier</Button>
          <Button variant="primary" leftIcon={<Plus className="w-4 h-4" />} onClick={() => setPoModal(true)}>Create PO</Button>
        </div>
      </div>

      {loading ? (
        <Card className="p-8 text-center text-sm text-slate-500">Loading purchase workspace...</Card>
      ) : loadError ? (
        <ErrorState message={loadError} onRetry={loadData} />
      ) : (
        <div className="space-y-6">
          <Card title="Purchase Orders">
            <div className="space-y-2">
              {orders.map((po) => (
                <div key={po.id} className="p-3 rounded-xl border border-slate-200 dark:border-slate-800 flex flex-wrap items-center justify-between gap-3">
                  <div>
                    <div className="flex items-center gap-2">
                      <span className="font-semibold text-sm">{po.orderNumber}</span>
                      <Badge variant={po.status === 'Received' ? 'success' : 'warning'}>{po.status}</Badge>
                    </div>
                    <p className="text-xs text-slate-500">Date: {po.orderDate} • Total: {po.grandTotal.toFixed(2)}</p>
                  </div>
                  <div className="flex gap-2">
                    {po.status === 'Draft' && (
                      <Button size="sm" variant="outline" leftIcon={<CheckCircle2 className="w-3.5 h-3.5" />} onClick={async () => {
                        await operationsService.approvePurchaseOrder(po.id);
                        await loadData();
                      }}>Approve</Button>
                    )}
                    {(po.status === 'Approved' || po.status === 'PartiallyReceived') && (
                      <Button size="sm" variant="primary" onClick={() => handleReceiveFull(po)}>Receive Goods</Button>
                    )}
                  </div>
                </div>
              ))}
            </div>
          </Card>

          <Card title="Supplier Bills">
            <div className="space-y-2 text-sm">
              {bills.map((bill) => (
                <div key={bill.id} className="p-3 rounded-xl border border-slate-200 dark:border-slate-800 flex items-center justify-between">
                  <div>
                    <span className="font-semibold">{bill.billNumber}</span>
                    <span className="text-xs text-slate-500 ml-2">Paid {bill.paidAmount.toFixed(2)} / {bill.totalAmount.toFixed(2)}</span>
                  </div>
                  <div className="flex items-center gap-2">
                    <Badge variant={bill.status === 'Paid' ? 'success' : 'warning'}>{bill.status}</Badge>
                    {bill.status !== 'Paid' && (
                      <Button size="sm" variant="outline" onClick={async () => {
                        await operationsService.payBill(bill.id, {
                          paymentDate: new Date().toISOString().slice(0, 10),
                          amount: bill.totalAmount - bill.paidAmount,
                          paymentMethod: 'BankTransfer',
                        });
                        await loadData();
                      }}>Pay Balance</Button>
                    )}
                  </div>
                </div>
              ))}
            </div>
          </Card>
        </div>
      )}

      <Modal isOpen={supModal} onClose={() => setSupModal(false)} title="Add Supplier">
        <form onSubmit={handleCreateSupplier} className="space-y-3">
          <Input label="Supplier Name" value={supName} onChange={(e) => setSupName(e.target.value)} required />
          <Input label="Code" value={supCode} onChange={(e) => setSupCode(e.target.value.toUpperCase())} required />
          <Input label="Phone" value={supPhone} onChange={(e) => setSupPhone(e.target.value)} />
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setSupModal(false)}>Cancel</Button>
            <Button type="submit" variant="primary">Save Supplier</Button>
          </div>
        </form>
      </Modal>

      <Modal isOpen={poModal} onClose={() => setPoModal(false)} title="Create Purchase Order">
        <form onSubmit={handleCreatePo} className="space-y-3">
          <div>
            <label className="block text-xs font-medium mb-1">Supplier</label>
            <select value={poSupId} onChange={(e) => setPoSupId(e.target.value)} className="w-full rounded-xl border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-2 text-sm">
              {suppliers.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}
            </select>
          </div>
          <div>
            <label className="block text-xs font-medium mb-1">Warehouse</label>
            <select value={poWhId} onChange={(e) => setPoWhId(e.target.value)} className="w-full rounded-xl border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-2 text-sm">
              {warehouses.map((w) => <option key={w.id} value={w.id}>{w.name}</option>)}
            </select>
          </div>
          <div>
            <label className="block text-xs font-medium mb-1">Product</label>
            <select value={poProdId} onChange={(e) => setPoProdId(e.target.value)} className="w-full rounded-xl border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-2 text-sm">
              {products.map((p) => <option key={p.id} value={p.id}>{p.sku} — {p.name}</option>)}
            </select>
          </div>
          <div className="grid grid-cols-2 gap-2">
            <Input label="Quantity" type="number" step="0.01" value={poQty} onChange={(e) => setPoQty(e.target.value)} required />
            <Input label="Unit Cost" type="number" step="0.01" value={poCost} onChange={(e) => setPoCost(e.target.value)} required />
          </div>
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setPoModal(false)}>Cancel</Button>
            <Button type="submit" variant="primary">Create PO</Button>
          </div>
        </form>
      </Modal>
    </div>
  );
};

export default PurchasePage;
