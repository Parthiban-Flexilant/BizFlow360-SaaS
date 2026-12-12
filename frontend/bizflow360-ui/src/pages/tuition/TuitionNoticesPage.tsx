import React, { useCallback, useEffect, useState } from 'react';
import { Bell, Plus, Trash2, RotateCcw, Share2 } from 'lucide-react';
import { Card } from '../../components/common/Card';
import { Button } from '../../components/common/Button';
import { Input } from '../../components/common/Input';
import { Badge } from '../../components/common/Badge';
import { Modal } from '../../components/common/Modal';
import { ErrorState } from '../../components/feedback/ErrorState';
import { EmptyState } from '../../components/feedback/EmptyState';
import { useToast } from '../../context/ToastContext';
import { tuitionService } from '../../api/services/tuitionService';
import type { TuitionBatchDto, TuitionMasterDto, TuitionNoticeDto } from '../../api/types/tuition';

export const TuitionNoticesPage: React.FC = () => {
  const { success, error: toastError } = useToast();
  const [notices, setNotices] = useState<TuitionNoticeDto[]>([]);
  const [batches, setBatches] = useState<TuitionBatchDto[]>([]);
  const [classes, setClasses] = useState<TuitionMasterDto[]>([]);
  const [includeInactive, setIncludeInactive] = useState(false);
  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  const [modalOpen, setModalOpen] = useState(false);
  const [title, setTitle] = useState('');
  const [message, setMessage] = useState('');
  const [noticeType, setNoticeType] = useState('General');
  const [targetBatchId, setTargetBatchId] = useState('');
  const [targetClassId, setTargetClassId] = useState('');
  const [startDate, setStartDate] = useState(() => new Date().toISOString().slice(0, 10));
  const [expiryDate, setExpiryDate] = useState('');
  const [saving, setSaving] = useState(false);

  const loadData = useCallback(async (signal?: AbortSignal) => {
    setIsLoading(true);
    setLoadError(null);
    try {
      const [nRes, bRes, cRes] = await Promise.all([
        tuitionService.getNotices(includeInactive, signal),
        tuitionService.getBatches({ includeInactive: false, page: 1, pageSize: 100 }, signal),
        tuitionService.getMasters('classes', { includeInactive: false }, signal),
      ]);
      if (nRes.success && nRes.data) setNotices(nRes.data);
      if (bRes.success && bRes.data) setBatches(bRes.data.items);
      if (cRes.success && cRes.data) setClasses(cRes.data);
    } catch (err: unknown) {
      if ((err as { isCanceled?: boolean })?.isCanceled) return;
      setLoadError(err instanceof Error ? err.message : 'Unable to load notices.');
    } finally {
      setIsLoading(false);
    }
  }, [includeInactive]);

  useEffect(() => {
    const c = new AbortController();
    void loadData(c.signal);
    return () => c.abort();
  }, [loadData]);

  const handleCreate = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    try {
      const res = await tuitionService.createNotice({
        title,
        message,
        noticeType,
        targetBatchId: targetBatchId || null,
        targetClassId: targetClassId || null,
        startDate,
        expiryDate: expiryDate || null,
      });
      if (!res.success) throw new Error(res.message || 'Could not create notice.');
      success('Notice published', title);
      setModalOpen(false);
      setTitle('');
      setMessage('');
      await loadData();
    } catch (err) {
      toastError('Publish failed', err instanceof Error ? err.message : 'Could not create notice.');
    } finally {
      setSaving(false);
    }
  };

  const handleWhatsAppShare = (notice: TuitionNoticeDto) => {
    const text = encodeURIComponent(`*${notice.title}* (${notice.noticeType})\n${notice.message}\nDate: ${notice.startDate}`);
    window.open(`https://wa.me/?text=${text}`, '_blank', 'noopener,noreferrer');
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
            <Bell className="w-6 h-6 text-blue-600" />
            Notices &amp; Announcements
          </h1>
          <p className="text-sm text-slate-500 mt-1">Publish batch/class announcements and share them with parents or students.</p>
        </div>
        <div className="flex items-center gap-3">
          <label className="inline-flex items-center gap-2 text-xs text-slate-600 dark:text-slate-300">
            <input type="checkbox" checked={includeInactive} onChange={(e) => setIncludeInactive(e.target.checked)} />
            Show inactive
          </label>
          <Button variant="primary" leftIcon={<Plus className="w-4 h-4" />} onClick={() => setModalOpen(true)}>
            Add Notice
          </Button>
        </div>
      </div>

      {loadError ? (
        <ErrorState title="Unable to load notices" message={loadError} onRetry={() => void loadData()} />
      ) : isLoading ? (
        <Card className="p-8 text-center text-sm text-slate-500">Loading notices...</Card>
      ) : notices.length === 0 ? (
        <EmptyState title="No notices yet" description="Publish announcements for batches, classes, or the whole centre." actionLabel="Add Notice" onAction={() => setModalOpen(true)} />
      ) : (
        <div className="space-y-3">
          {notices.map((n) => (
            <Card key={n.id}>
              <div className="flex flex-col sm:flex-row sm:items-start justify-between gap-3">
                <div className="space-y-1">
                  <div className="flex items-center gap-2 flex-wrap">
                    <h3 className="font-semibold text-slate-900 dark:text-slate-100">{n.title}</h3>
                    <Badge variant="neutral">{n.noticeType}</Badge>
                    <Badge variant={n.status ? 'success' : 'warning'}>{n.status ? 'Active' : 'Inactive'}</Badge>
                  </div>
                  <p className="text-sm text-slate-600 dark:text-slate-300 whitespace-pre-line">{n.message}</p>
                  <p className="text-xs text-slate-400">Start: {n.startDate}{n.expiryDate ? ` • Expires: ${n.expiryDate}` : ''}</p>
                </div>
                <div className="flex items-center gap-2 shrink-0">
                  <Button size="sm" variant="outline" leftIcon={<Share2 className="w-3.5 h-3.5" />} onClick={() => handleWhatsAppShare(n)}>
                    WhatsApp
                  </Button>
                  {n.status ? (
                    <Button size="sm" variant="ghost" leftIcon={<Trash2 className="w-3.5 h-3.5" />} onClick={async () => {
                      await tuitionService.deactivateNotice(n.id);
                      await loadData();
                    }}>Deactivate</Button>
                  ) : (
                    <Button size="sm" variant="outline" leftIcon={<RotateCcw className="w-3.5 h-3.5" />} onClick={async () => {
                      await tuitionService.restoreNotice(n.id);
                      await loadData();
                    }}>Restore</Button>
                  )}
                </div>
              </div>
            </Card>
          ))}
        </div>
      )}

      <Modal isOpen={modalOpen} onClose={() => setModalOpen(false)} title="Publish Tuition Notice">
        <form onSubmit={handleCreate} className="space-y-3">
          <Input label="Notice Title" value={title} onChange={(e) => setTitle(e.target.value)} required />
          <div>
            <label className="block text-xs font-medium mb-1">Notice Type</label>
            <select value={noticeType} onChange={(e) => setNoticeType(e.target.value)} className="w-full rounded-xl border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-2 text-sm">
              <option value="General">General</option>
              <option value="Exam">Exam</option>
              <option value="Fee">Fee</option>
              <option value="Holiday">Holiday</option>
              <option value="Urgent">Urgent</option>
            </select>
          </div>
          <div>
            <label className="block text-xs font-medium mb-1">Message</label>
            <textarea value={message} onChange={(e) => setMessage(e.target.value)} rows={3} required className="w-full rounded-xl border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-2 text-sm" />
          </div>
          <div className="grid grid-cols-2 gap-2">
            <div>
              <label className="block text-xs font-medium mb-1">Target Batch (Optional)</label>
              <select value={targetBatchId} onChange={(e) => setTargetBatchId(e.target.value)} className="w-full rounded-xl border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-2 text-sm">
                <option value="">All Batches</option>
                {batches.map((b) => <option key={b.id} value={b.id}>{b.batchName}</option>)}
              </select>
            </div>
            <div>
              <label className="block text-xs font-medium mb-1">Target Class (Optional)</label>
              <select value={targetClassId} onChange={(e) => setTargetClassId(e.target.value)} className="w-full rounded-xl border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-2 text-sm">
                <option value="">All Classes</option>
                {classes.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
              </select>
            </div>
          </div>
          <div className="grid grid-cols-2 gap-2">
            <Input label="Start Date" type="date" value={startDate} onChange={(e) => setStartDate(e.target.value)} required />
            <Input label="Expiry Date (Optional)" type="date" value={expiryDate} onChange={(e) => setExpiryDate(e.target.value)} />
          </div>
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setModalOpen(false)}>Cancel</Button>
            <Button type="submit" variant="primary" disabled={saving}>{saving ? 'Publishing...' : 'Publish Notice'}</Button>
          </div>
        </form>
      </Modal>
    </div>
  );
};

export default TuitionNoticesPage;
