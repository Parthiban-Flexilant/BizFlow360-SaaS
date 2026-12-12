import React, { useCallback, useEffect, useState } from 'react';
import { Shield, Users, CreditCard, History, Building2, Plus, Settings, Key, Activity } from 'lucide-react';
import { Card } from '../components/common/Card';
import { Button } from '../components/common/Button';
import { Input } from '../components/common/Input';
import { Badge } from '../components/common/Badge';
import { Modal } from '../components/common/Modal';
import { ErrorState } from '../components/feedback/ErrorState';
import { useToast } from '../context/ToastContext';
import {
  coreSaasService,
  type AuditLogItem,
  type EmailDeliveryLogItem,
  type OrganizationApiKeyItem,
  type OrganizationMemberItem,
  type OrganizationProfile,
  type OrganizationSettingItem,
  type OrganizationSubscriptionItem,
  type OrganizationUsageItem,
  type OrganizationWebhookItem,
  type RolePermissionItem,
  type SubscriptionPlanItem,
  type UserSessionLogItem,
  type NotificationTemplateItem,
} from '../api/services/coreSaasService';

type TabKey = 'profile' | 'team' | 'subscription' | 'settings' | 'security' | 'audit';

export const SaasAdminPage: React.FC = () => {
  const { success, error: showError } = useToast();
  const [tab, setTab] = useState<TabKey>('profile');
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  const [profile, setProfile] = useState<OrganizationProfile | null>(null);
  const [orgName, setOrgName] = useState('');
  const [orgEmail, setOrgEmail] = useState('');
  const [orgPhone, setOrgPhone] = useState('');
  const [orgTax, setOrgTax] = useState('');

  const [members, setMembers] = useState<OrganizationMemberItem[]>([]);
  const [permissions, setPermissions] = useState<RolePermissionItem[]>([]);
  const [inviteOpen, setInviteOpen] = useState(false);
  const [inviteEmail, setInviteEmail] = useState('');
  const [inviteFirst, setInviteFirst] = useState('');
  const [inviteLast, setInviteLast] = useState('');
  const [inviteRole, setInviteRole] = useState(4);

  const [plans, setPlans] = useState<SubscriptionPlanItem[]>([]);
  const [subscription, setSubscription] = useState<OrganizationSubscriptionItem | null>(null);

  const [auditLogs, setAuditLogs] = useState<AuditLogItem[]>([]);
  const [auditSearch, setAuditSearch] = useState('');

  const [settings, setSettings] = useState<OrganizationSettingItem | null>(null);
  const [smtpPassword, setSmtpPassword] = useState('');
  const [testEmailTo, setTestEmailTo] = useState('');
  const [emailLogs, setEmailLogs] = useState<EmailDeliveryLogItem[]>([]);
  const [templates, setTemplates] = useState<NotificationTemplateItem[]>([]);
  const [tplKey, setTplKey] = useState('INVOICE_ISSUED');
  const [tplChannel, setTplChannel] = useState('Email');
  const [tplSubject, setTplSubject] = useState('');
  const [tplBody, setTplBody] = useState('');

  const [usage, setUsage] = useState<OrganizationUsageItem | null>(null);
  const [sessions, setSessions] = useState<UserSessionLogItem[]>([]);
  const [apiKeys, setApiKeys] = useState<OrganizationApiKeyItem[]>([]);
  const [newKeyName, setNewKeyName] = useState('');
  const [createdRawKey, setCreatedRawKey] = useState<string | null>(null);
  const [webhooks, setWebhooks] = useState<OrganizationWebhookItem[]>([]);
  const [whName, setWhName] = useState('');
  const [whUrl, setWhUrl] = useState('');

  const loadAll = useCallback(async () => {
    setLoading(true);
    setLoadError(null);
    try {
      const [orgRes, memRes, permRes, planRes, subRes, logRes, setRes, tplRes, useRes, sesRes, keyRes, whRes, emailLogRes] = await Promise.all([
        coreSaasService.getOrganizationProfile(),
        coreSaasService.getMembers(),
        coreSaasService.getRolePermissions(),
        coreSaasService.getPlans(),
        coreSaasService.getSubscription(),
        coreSaasService.getAuditLogs(1, 25, ''),
        coreSaasService.getSettings().catch(() => null),
        coreSaasService.getTemplates().catch(() => null),
        coreSaasService.getUsage().catch(() => null),
        coreSaasService.getSessions().catch(() => null),
        coreSaasService.getApiKeys().catch(() => null),
        coreSaasService.getWebhooks().catch(() => null),
        coreSaasService.getEmailLogs().catch(() => null),
      ]);
      if (orgRes.data) {
        setProfile(orgRes.data);
        setOrgName(orgRes.data.name);
        setOrgEmail(orgRes.data.email ?? '');
        setOrgPhone(orgRes.data.phoneNumber ?? '');
        setOrgTax(orgRes.data.taxNumber ?? '');
      }
      setMembers(memRes.data ?? []);
      setPermissions(permRes.data ?? []);
      setPlans(planRes.data ?? []);
      setSubscription(subRes.data ?? null);
      setAuditLogs(logRes.data?.items ?? []);
      if (setRes?.data) setSettings(setRes.data);
      if (tplRes?.data) setTemplates(tplRes.data);
      if (useRes?.data) setUsage(useRes.data);
      if (sesRes?.data) setSessions(sesRes.data);
      if (keyRes?.data) setApiKeys(keyRes.data);
      if (whRes?.data) setWebhooks(whRes.data);
      if (emailLogRes?.data) setEmailLogs(emailLogRes.data);
    } catch (err) {
      setLoadError(err instanceof Error ? err.message : 'Failed to load workspace administration data.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadAll();
  }, [loadAll]);

  useEffect(() => {
    if (!auditSearch) return;
    const timer = setTimeout(() => {
      coreSaasService.getAuditLogs(1, 25, auditSearch)
        .then((res) => setAuditLogs(res.data?.items ?? []))
        .catch(() => undefined);
    }, 300);
    return () => clearTimeout(timer);
  }, [auditSearch]);

  const handleSaveOrg = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!profile) return;
    try {
      await coreSaasService.updateOrganizationProfile({
        name: orgName,
        email: orgEmail || undefined,
        phoneNumber: orgPhone || undefined,
        taxNumber: orgTax || undefined,
        currency: profile.currency,
        timeZone: profile.timeZone,
      });
      success('Organization updated', 'Organization profile saved.');
      await loadAll();
    } catch (err) {
      showError('Update failed', err instanceof Error ? err.message : 'Could not update organization.');
    }
  };

  const handleInvite = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      await coreSaasService.inviteMember({
        email: inviteEmail,
        firstName: inviteFirst,
        lastName: inviteLast,
        role: inviteRole,
      });
      success('Member added', `${inviteEmail} added to organization.`);
      setInviteOpen(false);
      setInviteEmail('');
      setInviteFirst('');
      setInviteLast('');
      await loadAll();
    } catch (err) {
      showError('Invite failed', err instanceof Error ? err.message : 'Could not add member.');
    }
  };

  const handleSelectPlan = async (planId: string) => {
    try {
      await coreSaasService.selectPlan(planId, true);
      success('Plan updated', 'Organization subscription updated.');
      await loadAll();
    } catch (err) {
      showError('Plan update failed', err instanceof Error ? err.message : 'Could not update plan.');
    }
  };

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold tracking-tight text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
          <Shield className="w-6 h-6 text-blue-600" />
          Workspace Administration
        </h1>
        <p className="text-sm text-slate-500 dark:text-slate-400 mt-1">
          Manage organization profile, team roles &amp; permissions, subscription entitlements, and audit trail.
        </p>
      </div>

      <div className="flex flex-wrap gap-2">
        {[
          { key: 'profile' as TabKey, label: 'Organization Profile', icon: Building2 },
          { key: 'team' as TabKey, label: 'Team & Roles', icon: Users },
          { key: 'subscription' as TabKey, label: 'Subscription & Modules', icon: CreditCard },
          { key: 'settings' as TabKey, label: 'Settings & Comms', icon: Settings },
          { key: 'security' as TabKey, label: 'Usage, API & Sessions', icon: Key },
          { key: 'audit' as TabKey, label: 'Audit Logs', icon: History },
        ].map((item) => {
          const Icon = item.icon;
          return (
            <Button
              key={item.key}
              variant={tab === item.key ? 'primary' : 'outline'}
              size="sm"
              leftIcon={<Icon className="w-4 h-4" />}
              onClick={() => setTab(item.key)}
            >
              {item.label}
            </Button>
          );
        })}
      </div>

      {loading ? (
        <Card className="p-8 text-center text-sm text-slate-500">Loading workspace administration...</Card>
      ) : loadError ? (
        <ErrorState message={loadError} onRetry={loadAll} />
      ) : (
        <>
          {tab === 'profile' && profile && (
            <Card title="Organization Profile" className="bg-white dark:bg-slate-900">
              <form onSubmit={handleSaveOrg} className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <Input label="Organization Name" value={orgName} onChange={(e) => setOrgName(e.target.value)} required />
                <Input label="Slug" value={profile.slug} disabled />
                <Input label="Contact Email" type="email" value={orgEmail} onChange={(e) => setOrgEmail(e.target.value)} />
                <Input label="Phone Number" value={orgPhone} onChange={(e) => setOrgPhone(e.target.value)} />
                <Input label="Tax / GST Number" value={orgTax} onChange={(e) => setOrgTax(e.target.value)} />
                <Input label="Currency / Timezone" value={`${profile.currency} • ${profile.timeZone}`} disabled />
                <div className="md:col-span-2 flex justify-end">
                  <Button type="submit" variant="primary">Save Profile</Button>
                </div>
              </form>
            </Card>
          )}

          {tab === 'team' && (
            <div className="space-y-6">
              <Card
                title="Organization Members"
                action={
                  <Button size="sm" variant="primary" leftIcon={<Plus className="w-4 h-4" />} onClick={() => setInviteOpen(true)}>
                    Add Member
                  </Button>
                }
              >
                <div className="overflow-x-auto">
                  <table className="w-full text-sm text-left">
                    <thead>
                      <tr className="border-b border-slate-200 dark:border-slate-800 text-xs text-slate-500 uppercase">
                        <th className="py-2 pr-4">Member</th>
                        <th className="py-2 pr-4">Role</th>
                        <th className="py-2 pr-4">Status</th>
                        <th className="py-2 text-right">Actions</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-100 dark:divide-slate-800">
                      {members.map((m) => (
                        <tr key={m.id}>
                          <td className="py-3 pr-4">
                            <p className="font-medium text-slate-900 dark:text-slate-100">{m.fullName}</p>
                            <p className="text-xs text-slate-500">{m.email}</p>
                          </td>
                          <td className="py-3 pr-4">
                            <select
                              aria-label={`Role for ${m.email}`}
                              value={m.role}
                              onChange={async (e) => {
                                await coreSaasService.updateMemberRole(m.id, Number(e.target.value));
                                success('Role updated', `Updated role for ${m.email}.`);
                                await loadAll();
                              }}
                              className="rounded-lg border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-800 px-2 py-1 text-xs"
                            >
                              {permissions.map((p) => (
                                <option key={p.role} value={p.role}>{p.roleName}</option>
                              ))}
                            </select>
                          </td>
                          <td className="py-3 pr-4">
                            <Badge variant={m.isActive ? 'success' : 'warning'}>{m.isActive ? 'Active' : 'Inactive'}</Badge>
                          </td>
                          <td className="py-3 text-right">
                            {m.role !== 1 && (
                              <Button
                                size="sm"
                                variant="outline"
                                onClick={async () => {
                                  await coreSaasService.setMemberStatus(m.id, !m.isActive);
                                  await loadAll();
                                }}
                              >
                                {m.isActive ? 'Deactivate' : 'Activate'}
                              </Button>
                            )}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </Card>

              <Card title="Role Permission Matrix">
                <div className="grid grid-cols-1 md:grid-cols-3 gap-3">
                  {permissions.map((p) => (
                    <div key={p.role} className="p-3 rounded-xl border border-slate-200 dark:border-slate-800">
                      <p className="font-semibold text-sm text-slate-900 dark:text-slate-100">{p.roleName}</p>
                      <div className="flex flex-wrap gap-1 mt-2">
                        {p.permissions.map((perm) => (
                          <Badge key={perm} variant="neutral">{perm}</Badge>
                        ))}
                      </div>
                    </div>
                  ))}
                </div>
              </Card>
            </div>
          )}

          {tab === 'subscription' && (
            <div className="space-y-4">
              {subscription && (
                <Card title="Current Subscription">
                  <div className="flex flex-wrap items-center justify-between gap-4">
                    <div>
                      <p className="text-lg font-bold text-slate-900 dark:text-slate-100">{subscription.planName} Plan</p>
                      <p className="text-xs text-slate-500">Status: {subscription.status} • Modules: {subscription.includedModules.join(', ')}</p>
                    </div>
                    <Badge variant="success">{subscription.status}</Badge>
                  </div>
                </Card>
              )}

              <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
                {plans.map((plan) => {
                  const isCurrent = subscription?.planId === plan.id;
                  return (
                    <Card key={plan.id} title={plan.name} className="bg-white dark:bg-slate-900">
                      <p className="text-2xl font-bold text-slate-900 dark:text-slate-100">${plan.monthlyPrice}<span className="text-xs font-normal text-slate-500">/mo</span></p>
                      <p className="text-xs text-slate-500 mt-1">{plan.description}</p>
                      <p className="text-xs text-slate-600 dark:text-slate-300 mt-3">Up to {plan.maxUsers} users • {plan.maxBranches} branches</p>
                      <div className="flex flex-wrap gap-1 mt-3">
                        {plan.includedModules.map((m) => (
                          <Badge key={m} variant="neutral">{m}</Badge>
                        ))}
                      </div>
                      <div className="mt-4">
                        <Button
                          variant={isCurrent ? 'outline' : 'primary'}
                          className="w-full"
                          disabled={isCurrent}
                          onClick={() => handleSelectPlan(plan.id)}
                        >
                          {isCurrent ? 'Current Plan' : `Switch to ${plan.name}`}
                        </Button>
                      </div>
                    </Card>
                  );
                })}
              </div>
            </div>
          )}

          {tab === 'settings' && settings && (
            <div className="space-y-6">
              <Card title="Operational & Communication Provider Settings">
                <form
                  onSubmit={async (e) => {
                    e.preventDefault();
                    try {
                      await coreSaasService.saveSettings({
                        ...settings,
                        smtpPassword: smtpPassword || undefined,
                        isEmailConfigured: Boolean(settings.smtpHost && settings.senderEmail),
                      });
                      setSmtpPassword('');
                      success('Settings saved', 'Organization settings updated.');
                      await loadAll();
                    } catch (err) {
                      showError('Save failed', err instanceof Error ? err.message : 'Could not save settings.');
                    }
                  }}
                  className="grid grid-cols-1 md:grid-cols-3 gap-4"
                >
                  <Input label="Invoice Prefix" value={settings.invoicePrefix} onChange={(e) => setSettings({ ...settings, invoicePrefix: e.target.value })} />
                  <Input label="Fiscal Year Start Month (1-12)" type="number" min={1} max={12} value={String(settings.fiscalYearStartMonth)} onChange={(e) => setSettings({ ...settings, fiscalYearStartMonth: Number(e.target.value) })} />
                  <Input label="SMTP Host" value={settings.smtpHost ?? ''} onChange={(e) => setSettings({ ...settings, smtpHost: e.target.value })} placeholder="smtp.gmail.com" />
                  <Input label="SMTP Port" type="number" value={String(settings.smtpPort ?? 587)} onChange={(e) => setSettings({ ...settings, smtpPort: Number(e.target.value) })} placeholder="587" />
                  <Input label="SMTP Username" value={settings.smtpUsername ?? ''} onChange={(e) => setSettings({ ...settings, smtpUsername: e.target.value })} placeholder="user@gmail.com" />
                  <Input label={settings.hasSmtpPassword ? 'SMTP Password (Saved — leave blank to keep)' : 'SMTP Password / App Password'} type="password" value={smtpPassword} onChange={(e) => setSmtpPassword(e.target.value)} placeholder="••••••••" />
                  <Input label="Sender Name" value={settings.senderName ?? ''} onChange={(e) => setSettings({ ...settings, senderName: e.target.value })} placeholder="BizFlow360" />
                  <Input label="Sender Email" value={settings.senderEmail ?? ''} onChange={(e) => setSettings({ ...settings, senderEmail: e.target.value })} placeholder="noreply@company.com" />
                  <div className="flex items-end pb-2">
                    <label className="inline-flex items-center gap-2 text-sm text-slate-700 dark:text-slate-300">
                      <input type="checkbox" checked={settings.smtpUseSsl} onChange={(e) => setSettings({ ...settings, smtpUseSsl: e.target.checked })} />
                      Use SSL / TLS
                    </label>
                  </div>
                  <Input label="SMS Provider" value={settings.smsProvider ?? ''} onChange={(e) => setSettings({ ...settings, smsProvider: e.target.value })} placeholder="Twilio / MSG91" />
                  <Input label="WhatsApp Provider" value={settings.whatsAppProvider ?? ''} onChange={(e) => setSettings({ ...settings, whatsAppProvider: e.target.value })} placeholder="Meta Cloud API (Manual fallback active)" />
                  <div className="md:col-span-3 flex items-center justify-between">
                    <span className="text-xs text-slate-500">
                      SMTP Email Status: <strong>{settings.isEmailConfigured ? 'Configured & Ready' : 'Not Configured'}</strong>
                    </span>
                    <Button type="submit" variant="primary">Save Settings</Button>
                  </div>
                </form>
              </Card>

              <Card title="Test SMTP Delivery & Recent Email Logs">
                <form
                  onSubmit={async (e) => {
                    e.preventDefault();
                    try {
                      await coreSaasService.sendTestEmail(testEmailTo);
                      success('Test email sent', `Email delivered to ${testEmailTo}.`);
                      setTestEmailTo('');
                      await loadAll();
                    } catch (err) {
                      showError('Email failed', err instanceof Error ? err.message : 'SMTP delivery failed.');
                      await loadAll();
                    }
                  }}
                  className="flex gap-2 mb-4 max-w-md"
                >
                  <Input type="email" placeholder="recipient@example.com" value={testEmailTo} onChange={(e) => setTestEmailTo(e.target.value)} required />
                  <Button type="submit" variant="outline">Send Test Email</Button>
                </form>
                <div className="space-y-2">
                  {emailLogs.length === 0 ? (
                    <p className="text-xs text-slate-500">No email deliveries recorded yet.</p>
                  ) : (
                    emailLogs.slice(0, 10).map((log) => (
                      <div key={log.id} className="p-2.5 rounded-xl border border-slate-200 dark:border-slate-800 flex items-center justify-between text-xs">
                        <div>
                          <span className="font-semibold">{log.subject}</span> -&gt; {log.recipientEmail}
                          {log.attachmentName && <span className="text-slate-400"> • Attachment: {log.attachmentName}</span>}
                          {log.errorMessage && <p className="text-red-500 mt-0.5">{log.errorMessage}</p>}
                        </div>
                        <Badge variant={log.status === 'Sent' ? 'success' : 'danger'}>{log.status}</Badge>
                      </div>
                    ))
                  )}
                </div>
              </Card>

              <Card title="Notification Templates">
                <form
                  onSubmit={async (e) => {
                    e.preventDefault();
                    try {
                      await coreSaasService.saveTemplate({ templateKey: tplKey, channel: tplChannel, subject: tplSubject, bodyTemplate: tplBody });
                      success('Template saved', `${tplKey} (${tplChannel}) saved.`);
                      setTplSubject('');
                      setTplBody('');
                      await loadAll();
                    } catch (err) {
                      showError('Template error', err instanceof Error ? err.message : 'Could not save template.');
                    }
                  }}
                  className="grid grid-cols-1 md:grid-cols-4 gap-3 mb-4"
                >
                  <Input label="Template Key" value={tplKey} onChange={(e) => setTplKey(e.target.value)} required />
                  <Input label="Channel" value={tplChannel} onChange={(e) => setTplChannel(e.target.value)} required />
                  <Input label="Subject" value={tplSubject} onChange={(e) => setTplSubject(e.target.value)} required />
                  <Input label="Body Template" value={tplBody} onChange={(e) => setTplBody(e.target.value)} required />
                  <div className="md:col-span-4 flex justify-end">
                    <Button type="submit" size="sm" variant="outline">Save Template</Button>
                  </div>
                </form>
                <div className="space-y-2">
                  {templates.map((t) => (
                    <div key={t.id} className="p-3 rounded-xl border border-slate-200 dark:border-slate-800 flex items-center justify-between text-xs">
                      <div>
                        <span className="font-semibold">{t.templateKey}</span> <Badge variant="brand">{t.channel}</Badge>
                        <p className="text-slate-500 mt-0.5">{t.subject}</p>
                      </div>
                      <Badge variant={t.isActive ? 'success' : 'neutral'}>{t.isActive ? 'Active' : 'Inactive'}</Badge>
                    </div>
                  ))}
                </div>
              </Card>
            </div>
          )}

          {tab === 'security' && (
            <div className="space-y-6">
              {usage && (
                <Card title="Plan Usage & Limits">
                  <div className="grid grid-cols-2 md:grid-cols-4 gap-4 text-sm">
                    <div className="p-3 rounded-xl bg-slate-50 dark:bg-slate-800/50">
                      <p className="text-xs text-slate-500">Plan</p>
                      <p className="font-semibold">{usage.planName} ({usage.subscriptionStatus})</p>
                    </div>
                    <div className="p-3 rounded-xl bg-slate-50 dark:bg-slate-800/50">
                      <p className="text-xs text-slate-500">Users</p>
                      <p className="font-semibold">{usage.activeUsers} / {usage.maxUsers}</p>
                    </div>
                    <div className="p-3 rounded-xl bg-slate-50 dark:bg-slate-800/50">
                      <p className="text-xs text-slate-500">Branches</p>
                      <p className="font-semibold">{usage.activeBranches} / {usage.maxBranches}</p>
                    </div>
                    <div className="p-3 rounded-xl bg-slate-50 dark:bg-slate-800/50">
                      <p className="text-xs text-slate-500">Trial Remaining</p>
                      <p className="font-semibold">{usage.trialDaysRemaining ?? 'N/A'} days</p>
                    </div>
                  </div>
                </Card>
              )}

              <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
                <Card title="Organization API Keys">
                  <form
                    onSubmit={async (e) => {
                      e.preventDefault();
                      try {
                        const res = await coreSaasService.createApiKey({ name: newKeyName, scopesCsv: 'read,write' });
                        if (res.data) setCreatedRawKey(res.data.plaintextKey);
                        setNewKeyName('');
                        await loadAll();
                      } catch (err) {
                        showError('Key creation failed', err instanceof Error ? err.message : 'Error');
                      }
                    }}
                    className="flex gap-2 mb-3"
                  >
                    <Input placeholder="API Key Name" value={newKeyName} onChange={(e) => setNewKeyName(e.target.value)} required />
                    <Button type="submit" size="sm" variant="primary">Generate</Button>
                  </form>
                  {createdRawKey && (
                    <div className="mb-3 p-2 rounded-lg bg-amber-50 dark:bg-amber-900/20 text-xs font-mono break-all">
                      Copy now (shown once): {createdRawKey}
                    </div>
                  )}
                  <div className="space-y-2">
                    {apiKeys.map((k) => (
                      <div key={k.id} className="p-2.5 rounded-xl border border-slate-200 dark:border-slate-800 flex items-center justify-between text-xs">
                        <div>
                          <span className="font-semibold">{k.name}</span> <span className="text-slate-400">({k.keyPrefix}...)</span>
                        </div>
                        {k.isActive ? (
                          <Button size="sm" variant="outline" onClick={async () => { await coreSaasService.revokeApiKey(k.id); await loadAll(); }}>Revoke</Button>
                        ) : (
                          <Badge variant="neutral">Revoked</Badge>
                        )}
                      </div>
                    ))}
                  </div>
                </Card>

                <Card title="Outbound Webhooks">
                  <form
                    onSubmit={async (e) => {
                      e.preventDefault();
                      try {
                        await coreSaasService.createWebhook({ name: whName, targetUrl: whUrl, eventsCsv: 'invoice.created,payment.received' });
                        setWhName('');
                        setWhUrl('');
                        await loadAll();
                      } catch (err) {
                        showError('Webhook error', err instanceof Error ? err.message : 'Error');
                      }
                    }}
                    className="grid grid-cols-1 gap-2 mb-3"
                  >
                    <Input placeholder="Webhook Name" value={whName} onChange={(e) => setWhName(e.target.value)} required />
                    <div className="flex gap-2">
                      <Input placeholder="https://example.com/webhook" value={whUrl} onChange={(e) => setWhUrl(e.target.value)} required />
                      <Button type="submit" size="sm" variant="primary">Add</Button>
                    </div>
                  </form>
                  <div className="space-y-2">
                    {webhooks.map((w) => (
                      <div key={w.id} className="p-2.5 rounded-xl border border-slate-200 dark:border-slate-800 flex items-center justify-between text-xs">
                        <div className="truncate mr-2">
                          <span className="font-semibold">{w.name}</span>
                          <p className="text-slate-400 truncate">{w.targetUrl}</p>
                        </div>
                        <Button size="sm" variant="outline" onClick={async () => { await coreSaasService.setWebhookStatus(w.id, !w.isActive); await loadAll(); }}>
                          {w.isActive ? 'Disable' : 'Enable'}
                        </Button>
                      </div>
                    ))}
                  </div>
                </Card>
              </div>

              <Card title="Recent Login Sessions">
                {sessions.length === 0 ? (
                  <p className="text-xs text-slate-500 flex items-center gap-1.5"><Activity className="w-4 h-4" /> No session logs recorded yet.</p>
                ) : (
                  <div className="space-y-2">
                    {sessions.map((s) => (
                      <div key={s.id} className="p-2.5 rounded-xl border border-slate-200 dark:border-slate-800 flex items-center justify-between text-xs">
                        <span>{s.userEmail} • {s.ipAddress}</span>
                        <span className="text-slate-400">{new Date(s.loggedInAtUtc).toLocaleString()}</span>
                      </div>
                    ))}
                  </div>
                )}
              </Card>
            </div>
          )}

          {tab === 'audit' && (
            <Card title="Organization Audit Trail">
              <div className="mb-4 max-w-xs">
                <Input
                  placeholder="Filter audit logs..."
                  value={auditSearch}
                  onChange={(e) => setAuditSearch(e.target.value)}
                />
              </div>
              <div className="space-y-2">
                {auditLogs.length === 0 ? (
                  <p className="text-sm text-slate-500 py-4">No audit log entries recorded yet.</p>
                ) : (
                  auditLogs.map((log) => (
                    <div key={log.id} className="p-3 rounded-xl border border-slate-200 dark:border-slate-800 flex items-center justify-between gap-4 text-xs">
                      <div>
                        <span className="font-semibold text-slate-900 dark:text-slate-100">{log.action} {log.entityType}</span>
                        <p className="text-slate-500 mt-0.5">{log.summary}</p>
                      </div>
                      <span className="text-slate-400 shrink-0">{new Date(log.timestampUtc).toLocaleString()}</span>
                    </div>
                  ))
                )}
              </div>
            </Card>
          )}
        </>
      )}

      <Modal isOpen={inviteOpen} onClose={() => setInviteOpen(false)} title="Add Organization Member">
        <form onSubmit={handleInvite} className="space-y-4">
          <Input label="Email" type="email" value={inviteEmail} onChange={(e) => setInviteEmail(e.target.value)} required />
          <div className="grid grid-cols-2 gap-3">
            <Input label="First Name" value={inviteFirst} onChange={(e) => setInviteFirst(e.target.value)} required />
            <Input label="Last Name" value={inviteLast} onChange={(e) => setInviteLast(e.target.value)} required />
          </div>
          <div>
            <label className="block text-xs font-medium text-slate-700 dark:text-slate-300 mb-1">Role</label>
            <select
              value={inviteRole}
              onChange={(e) => setInviteRole(Number(e.target.value))}
              className="w-full rounded-xl border border-slate-300 dark:border-slate-700 bg-white dark:bg-slate-800 px-3 py-2 text-sm"
            >
              {permissions.filter((p) => p.role !== 1).map((p) => (
                <option key={p.role} value={p.role}>{p.roleName}</option>
              ))}
            </select>
          </div>
          <div className="flex justify-end gap-2">
            <Button type="button" variant="outline" onClick={() => setInviteOpen(false)}>Cancel</Button>
            <Button type="submit" variant="primary">Add Member</Button>
          </div>
        </form>
      </Modal>
    </div>
  );
};

export default SaasAdminPage;
