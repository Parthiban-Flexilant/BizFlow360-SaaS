import React, { useCallback, useEffect, useState } from 'react';
import { Package, Plus, Warehouse as WarehouseIcon, ArrowUpDown } from 'lucide-react';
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
  type StockBalanceItem,
  type StockLedgerItem,
  type WarehouseItem,
} from '../api/services/operationsService';

export const InventoryPage: React.FC = () => {
  const { success, error: showError } = useToast();
  const [products, setProducts] = useState<ProductItem[]>([]);
  const [warehouses, setWarehouses] = useState<WarehouseItem[]>([]);
  const [branches, setBranches] = useState<BranchItem[]>([]);
  const [stocks, setStocks] = useState<StockBalanceItem[]>([]);
  const [ledger, setLedger] = useState<StockLedgerItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [search, setSearch] = useState('');

  const [prodModal, setProdModal] = useState(false);
  const [sku, setSku] = useState('');
  const [prodName, setProdName] = useState('');
  const [costPrice, setCostPrice] = useState('0');
  const [sellingPrice, setSellingPrice] = useState('0');
  const [taxRate, setTaxRate] = useState('0');

  const [whModal, setWhModal] = useState(false);
  const [whName, setWhName] = useState('');
  const [whCode, setWhCode] = useState('');
  const [whBranchId, setWhBranchId] = useState('');

  const [adjModal, setAdjModal] = useState(false);
  const [adjWhId, setAdjWhId] = useState('');
  const [adjProdId, setAdjProdId] = useState('');
  const [adjQty, setAdjQty] = useState('1');
  const [adjNotes, setAdjNotes] = useState('');

  const loadData = useCallback(async () => {
    setLoading(true);
    setLoadError(null);
    try {
      const [pRes, wRes, bRes, sRes, lRes] = await Promise.all([
        operationsService.getProducts(search),
        operationsService.getWarehouses(),
        coreSaasService.getBranches(),
        operationsService.getStock(),
        operationsService.getLedger(),
      ]);
      setProducts(pRes.data ?? []);
      const whs = wRes.data ?? [];
      setWarehouses(whs);
      const brs = bRes.data ?? [];
      setBranches(brs);
      setStocks(sRes.data ?? []);
      setLedger(lRes.data ?? []);
      if (brs.length > 0 && !whBranchId) setWhBranchId(brs[0].id);
      if (whs.length > 0 && !adjWhId) setAdjWhId(whs[0].id);
    } catch (err) {
      setLoadError(err instanceof Error ? err.message : 'Failed to load inventory.');
    } finally {
      setLoading(false);
    }
  }, [search, whBranchId, adjWhId]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  const handleCreateProduct = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      await operationsService.createProduct({
        sku,
        name: prodName,
        costPrice: Number(costPrice),
        sellingPrice: Number(sellingPrice),
        taxRate: Number(taxRate),
        reorderLevel: 5,
        trackBatchExpiry: false,
      });
      success('Product created', `${prodName} (${sku.toUpperCase()}) added.`);
      setProdModal(false);
      setSku('');
      setProdName('');
      await loadData();
    } catch (err) {
      showError('Save failed', err instanceof Error ? err.message : 'Could not create product.');
    }
  };

  const handleCreateWarehouse = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      await operationsService.createWarehouse({
        branchId: whBranchId,
        name: whName,
        code: whCode,
        isDefault: warehouses.length === 0,
        allowNegativeStock: false,
      });
      success('Warehouse created', `${whName} added.`);
      setWhModal(false);
      setWhName('');
      setWhCode('');
      await loadData();
    } catch (err) {
      showError('Save failed', err instanceof Error ? err.message : 'Could not create warehouse.');
    }
  };

  const handleAdjustStock = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      await operationsService.adjustStock({
        warehouseId: adjWhId,
        productId: adjProdId,
        transactionType: 6,
        quantityDelta: Number(adjQty),
        unitCost: 0,
        notes: adjNotes || 'Manual stock adjustment',
      });
      success('Stock adjusted', 'Stock ledger updated.');
      setAdjModal(false);
      await loadData();
    } catch (err) {
      showError('Adjustment failed', err instanceof Error ? err.message : 'Could not adjust stock.');
    }
  };

  const getProductQty = (productId: string) =>
    stocks.filter((s) => s.productId === productId).reduce((sum, s) => sum + s.quantityOnHand, 0);

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold tracking-tight text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
            <Package className="w-6 h-6 text-blue-600" />
            Inventory &amp; Stock
          </h1>
          <p className="text-sm text-slate-500 mt-1">Manage products, warehouses, stock levels, and immutable stock ledger entries.</p>
        </div>
        <div className="flex flex-wrap gap-2">
          <Button variant="outline" leftIcon={<WarehouseIcon className="w-4 h-4" />} onClick={() => setWhModal(true)}>
            Add Warehouse
          </Button>
          <Button variant="outline" leftIcon={<ArrowUpDown className="w-4 h-4" />} onClick={() => {
            if (products.length > 0 && !adjProdId) setAdjProdId(products[0].id);
            setAdjModal(true);
          }}>
            Adjust Stock
          </Button>
          <Button variant="primary" leftIcon={<Plus className="w-4 h-4" />} onClick={() => setProdModal(true)}>
            Add Product
          </Button>
        </div>
      </div>

      {loading ? (
        <Card className="p-8 text-center text-sm text-slate-500">Loading inventory...</Card>
      ) : loadError ? (
        <ErrorState message={loadError} onRetry={loadData} />
      ) : (
        <div className="space-y-6">
          <Card title="Product Catalog &amp; Stock On Hand">
            <div className="mb-4 max-w-xs">
              <Input placeholder="Search SKU or name..." value={search} onChange={(e) => setSearch(e.target.value)} />
            </div>
            <div className="overflow-x-auto">
              <table className="w-full text-sm text-left">
                <thead>
                  <tr className="border-b border-slate-200 dark:border-slate-800 text-xs text-slate-500 uppercase">
                    <th className="py-2 pr-4">SKU</th>
                    <th className="py-2 pr-4">Product</th>
                    <th className="py-2 pr-4">Cost</th>
                    <th className="py-2 pr-4">Selling</th>
                    <th className="py-2 pr-4">On Hand</th>
                    <th className="py-2">Status</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100 dark:divide-slate-800">
                  {products.map((p) => {
                    const qty = getProductQty(p.id);
                    return (
                      <tr key={p.id}>
                        <td className="py-2.5 pr-4 font-mono text-xs">{p.sku}</td>
                        <td className="py-2.5 pr-4 font-medium">{p.name}</td>
                        <td className="py-2.5 pr-4">{p.costPrice.toFixed(2)}</td>
                        <td className="py-2.5 pr-4">{p.sellingPrice.toFixed(2)}</td>
                        <td className="py-2.5 pr-4 font-semibold">{qty}</td>
                        <td className="py-2.5">
                          <Badge variant={qty <= p.reorderLevel ? 'warning' : 'success'}>
                            {qty <= p.reorderLevel ? 'Low Stock' : 'In Stock'}
                          </Badge>
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          </Card>

          <Card title="Recent Stock Ledger">
            <div className="space-y-2 text-xs">
              {ledger.slice(0, 15).map((entry) => (
                <div key={entry.id} className="p-2.5 rounded-lg border border-slate-200 dark:border-slate-800 flex items-center justify-between">
                  <div>
                    <span className="font-semibold">{entry.transactionType}</span>
                    <span className="text-slate-500 ml-2">{entry.referenceType} {entry.referenceId}</span>
                  </div>
                  <div className="font-mono">
                    Delta: {entry.quantityDelta > 0 ? `+${entry.quantityDelta}` : entry.quantityDelta} • Bal: {entry.balanceAfter}
                  </div>
                </div>
              ))}
            </div>
          </Card>
        </div>
      )}

      <Modal isOpen={prodModal} onClose={() => setProdModal(false)} title="Add Inventory Product">
        <form onSubmit={handleCreateProduct} className="space-y-3">
          <Input label="SKU" value={sku} onChange={(e) => setSku(e.target.value.toUpperCase())} required />
          <Input label="Product Name" value={prodName} onChange={(e) => setProdName(e.target.value)} required />
          <div className="grid grid-cols-3 gap-2">
            <Input label="Cost Price" type="number" step="0.01" value={costPrice} onChange={(e) => setCostPrice(e.target.value)} required />
            <Input label="Selling Price" type="number" step="0.01" value={sellingPrice} onChange={(e) => setSellingPrice(e.target.value)} required />
            <Input label="Tax %" type="number" step="0.01" value={taxRate} onChange={(e) => setTaxRate(e.target.value)} required />
          </div>
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setProdModal(false)}>Cancel</Button>
            <Button type="submit" variant="primary">Save Product</Button>
          </div>
        </form>
      </Modal>

      <Modal isOpen={whModal} onClose={() => setWhModal(false)} title="Add Warehouse">
        <form onSubmit={handleCreateWarehouse} className="space-y-3">
          <div>
            <label className="block text-xs font-medium mb-1">Branch</label>
            <select value={whBranchId} onChange={(e) => setWhBranchId(e.target.value)} className="w-full rounded-xl border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-2 text-sm">
              {branches.map((b) => <option key={b.id} value={b.id}>{b.name}</option>)}
            </select>
          </div>
          <Input label="Warehouse Name" value={whName} onChange={(e) => setWhName(e.target.value)} required />
          <Input label="Code" value={whCode} onChange={(e) => setWhCode(e.target.value.toUpperCase())} required />
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setWhModal(false)}>Cancel</Button>
            <Button type="submit" variant="primary">Create Warehouse</Button>
          </div>
        </form>
      </Modal>

      <Modal isOpen={adjModal} onClose={() => setAdjModal(false)} title="Adjust Stock">
        <form onSubmit={handleAdjustStock} className="space-y-3">
          <div>
            <label className="block text-xs font-medium mb-1">Warehouse</label>
            <select value={adjWhId} onChange={(e) => setAdjWhId(e.target.value)} className="w-full rounded-xl border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-2 text-sm">
              {warehouses.map((w) => <option key={w.id} value={w.id}>{w.name}</option>)}
            </select>
          </div>
          <div>
            <label className="block text-xs font-medium mb-1">Product</label>
            <select value={adjProdId} onChange={(e) => setAdjProdId(e.target.value)} className="w-full rounded-xl border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-2 text-sm">
              {products.map((p) => <option key={p.id} value={p.id}>{p.sku} — {p.name}</option>)}
            </select>
          </div>
          <Input label="Quantity Delta (+/-)" type="number" step="0.01" value={adjQty} onChange={(e) => setAdjQty(e.target.value)} required />
          <Input label="Notes" value={adjNotes} onChange={(e) => setAdjNotes(e.target.value)} />
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setAdjModal(false)}>Cancel</Button>
            <Button type="submit" variant="primary">Apply Adjustment</Button>
          </div>
        </form>
      </Modal>
    </div>
  );
};

export default InventoryPage;
