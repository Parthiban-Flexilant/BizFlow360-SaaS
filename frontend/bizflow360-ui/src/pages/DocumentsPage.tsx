import React, { useCallback, useEffect, useState } from 'react';
import { FileText, Upload, Trash2, Mail } from 'lucide-react';
import { Card } from '../components/common/Card';
import { Button } from '../components/common/Button';
import { Input } from '../components/common/Input';
import { Badge } from '../components/common/Badge';
import { Modal } from '../components/common/Modal';
import { ErrorState } from '../components/feedback/ErrorState';
import { useToast } from '../context/ToastContext';
import { operationsService, type DocumentItem } from '../api/services/operationsService';

export const DocumentsPage: React.FC = () => {
  const { success, error: showError } = useToast();
  const [docs, setDocs] = useState<DocumentItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [uploadModal, setUploadModal] = useState(false);
  const [title, setTitle] = useState('');
  const [category, setCategory] = useState('General');
  const [file, setFile] = useState<File | null>(null);

  const [emailDoc, setEmailDoc] = useState<DocumentItem | null>(null);
  const [emailTo, setEmailTo] = useState('');
  const [emailSubject, setEmailSubject] = useState('');
  const [emailMessage, setEmailMessage] = useState('');
  const [sendingEmail, setSendingEmail] = useState(false);

  const loadData = useCallback(async () => {
    setLoading(true);
    setLoadError(null);
    try {
      const res = await operationsService.getDocuments();
      setDocs(res.data ?? []);
    } catch (err) {
      setLoadError(err instanceof Error ? err.message : 'Failed to load documents.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadData();
  }, [loadData]);

  const handleUpload = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!file) {
      showError('Validation error', 'Please select a file to upload.');
      return;
    }
    const fd = new FormData();
    fd.append('title', title);
    fd.append('category', category);
    fd.append('file', file);
    try {
      await operationsService.uploadDocument(fd);
      success('Uploaded', `${title} stored securely.`);
      setUploadModal(false);
      setTitle('');
      setFile(null);
      await loadData();
    } catch (err) {
      showError('Upload failed', err instanceof Error ? err.message : 'Could not upload document.');
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold tracking-tight text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
            <FileText className="w-6 h-6 text-blue-600" />
            Document Management
          </h1>
          <p className="text-sm text-slate-500 mt-1">Organization-scoped document storage with extension &amp; size validation and soft archiving.</p>
        </div>
        <Button variant="primary" leftIcon={<Upload className="w-4 h-4" />} onClick={() => setUploadModal(true)}>Upload Document</Button>
      </div>

      {loading ? (
        <Card className="p-8 text-center text-sm text-slate-500">Loading documents...</Card>
      ) : loadError ? (
        <ErrorState message={loadError} onRetry={loadData} />
      ) : (
        <Card title="Stored Documents">
          <div className="space-y-2 text-sm">
            {docs.map((d) => (
              <div key={d.id} className="p-3 rounded-xl border border-slate-200 dark:border-slate-800 flex items-center justify-between gap-3">
                <div>
                  <div className="flex items-center gap-2">
                    <span className="font-semibold">{d.title}</span>
                    <Badge variant="neutral">{d.category}</Badge>
                  </div>
                  <p className="text-xs text-slate-500">{d.fileName} • {(d.sizeBytes / 1024).toFixed(1)} KB</p>
                </div>
                <div className="flex items-center gap-2">
                  <Button
                    size="sm"
                    variant="outline"
                    leftIcon={<Mail className="w-3.5 h-3.5" />}
                    onClick={() => {
                      setEmailDoc(d);
                      setEmailSubject(`Document: ${d.title}`);
                      setEmailMessage(`Please find attached ${d.title} (${d.fileName}).`);
                    }}
                  >
                    Send Email
                  </Button>
                  <Button size="sm" variant="ghost" leftIcon={<Trash2 className="w-3.5 h-3.5" />} onClick={async () => {
                    await operationsService.deleteDocument(d.id);
                    await loadData();
                  }}>Archive</Button>
                </div>
              </div>
            ))}
          </div>
        </Card>
      )}

      <Modal isOpen={uploadModal} onClose={() => setUploadModal(false)} title="Upload Document">
        <form onSubmit={handleUpload} className="space-y-3">
          <Input label="Document Title" value={title} onChange={(e) => setTitle(e.target.value)} required />
          <Input label="Category" value={category} onChange={(e) => setCategory(e.target.value)} required />
          <div>
            <label className="block text-xs font-medium mb-1">File (max 10 MB)</label>
            <input type="file" onChange={(e) => setFile(e.target.files?.[0] ?? null)} required />
          </div>
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setUploadModal(false)}>Cancel</Button>
            <Button type="submit" variant="primary">Upload</Button>
          </div>
        </form>
      </Modal>

      <Modal isOpen={Boolean(emailDoc)} onClose={() => setEmailDoc(null)} title={`Send Document via Email${emailDoc ? ` — ${emailDoc.title}` : ''}`}>
        <form
          onSubmit={async (e) => {
            e.preventDefault();
            if (!emailDoc) return;
            setSendingEmail(true);
            try {
              await operationsService.sendDocumentEmail(emailDoc.id, {
                toEmail: emailTo,
                subject: emailSubject,
                message: emailMessage,
              });
              success('Email sent', `Document emailed to ${emailTo}.`);
              setEmailDoc(null);
              setEmailTo('');
            } catch (err) {
              showError('Email failed', err instanceof Error ? err.message : 'Could not send document email. Check SMTP settings.');
            } finally {
              setSendingEmail(false);
            }
          }}
          className="space-y-3"
        >
          <Input label="Recipient Email" type="email" value={emailTo} onChange={(e) => setEmailTo(e.target.value)} placeholder="client@example.com" required />
          <Input label="Subject" value={emailSubject} onChange={(e) => setEmailSubject(e.target.value)} required />
          <div>
            <label className="block text-xs font-medium mb-1">Message</label>
            <textarea
              rows={3}
              value={emailMessage}
              onChange={(e) => setEmailMessage(e.target.value)}
              className="w-full rounded-xl border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-2 text-sm"
            />
          </div>
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setEmailDoc(null)}>Cancel</Button>
            <Button type="submit" variant="primary" disabled={sendingEmail}>{sendingEmail ? 'Sending...' : 'Send Email'}</Button>
          </div>
        </form>
      </Modal>
    </div>
  );
};

export default DocumentsPage;
