import { apiClient } from '../apiClient';
import type { ApiResponse } from '../types';

export interface BranchItem {
  id: string;
  organizationId: string;
  name: string;
  branchCode: string;
  status: string;
  isMainBranch: boolean;
  address?: string | null;
  phoneNumber?: string | null;
  email?: string | null;
  createdAtUtc: string;
}

export interface SaveBranchPayload {
  name: string;
  branchCode: string;
  isMainBranch: boolean;
  address?: string;
  phoneNumber?: string;
  email?: string;
}

export interface OrganizationProfile {
  id: string;
  name: string;
  slug: string;
  businessType: number;
  status: string;
  email?: string | null;
  phoneNumber?: string | null;
  taxNumber?: string | null;
  currency: string;
  timeZone: string;
}

export interface OrganizationMemberItem {
  id: string;
  userId: string;
  fullName: string;
  email: string;
  role: number;
  isActive: boolean;
  joinedAtUtc: string;
}

export interface RolePermissionItem {
  role: number;
  roleName: string;
  permissions: string[];
}

export interface SubscriptionPlanItem {
  id: string;
  code: string;
  name: string;
  description?: string | null;
  monthlyPrice: number;
  annualPrice: number;
  maxUsers: number;
  maxBranches: number;
  includedModules: string[];
}

export interface OrganizationSubscriptionItem {
  id: string;
  planId: string;
  planCode: string;
  planName: string;
  status: string;
  startsAtUtc: string;
  endsAtUtc?: string | null;
  trialEndsAtUtc?: string | null;
  autoRenew: boolean;
  includedModules: string[];
}

export interface AuditLogItem {
  id: string;
  userId: string;
  userEmail?: string | null;
  action: string;
  entityType: string;
  entityId?: string | null;
  summary: string;
  timestampUtc: string;
}

export interface PagedResponse<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export const coreSaasService = {
  getBranches: (search?: string, includeInactive = false) =>
    apiClient.get<ApiResponse<BranchItem[]>>(
      `/branches?includeInactive=${includeInactive}${search ? `&search=${encodeURIComponent(search)}` : ''}`
    ).then((r) => r.data),
  createBranch: (payload: SaveBranchPayload) =>
    apiClient.post<ApiResponse<BranchItem>>('/branches', payload).then((r) => r.data),
  updateBranch: (id: string, payload: SaveBranchPayload) =>
    apiClient.put<ApiResponse<BranchItem>>(`/branches/${id}`, payload).then((r) => r.data),
  setBranchStatus: (id: string, isActive: boolean) =>
    apiClient.patch<ApiResponse<BranchItem>>(`/branches/${id}/status`, { isActive }).then((r) => r.data),
  setMainBranch: (id: string) =>
    apiClient.post<ApiResponse<BranchItem>>(`/branches/${id}/set-main`, {}).then((r) => r.data),

  getOrganizationProfile: () =>
    apiClient.get<ApiResponse<OrganizationProfile>>('/saas/organization').then((r) => r.data),
  updateOrganizationProfile: (payload: {
    name: string;
    email?: string;
    phoneNumber?: string;
    taxNumber?: string;
    currency: string;
    timeZone: string;
  }) => apiClient.put<ApiResponse<OrganizationProfile>>('/saas/organization', payload).then((r) => r.data),

  getMembers: () =>
    apiClient.get<ApiResponse<OrganizationMemberItem[]>>('/saas/members').then((r) => r.data),
  inviteMember: (payload: {
    email: string;
    firstName: string;
    lastName: string;
    role: number;
    initialPassword?: string;
  }) => apiClient.post<ApiResponse<OrganizationMemberItem>>('/saas/members', payload).then((r) => r.data),
  updateMemberRole: (id: string, role: number) =>
    apiClient.put<ApiResponse<OrganizationMemberItem>>(`/saas/members/${id}/role`, { role }).then((r) => r.data),
  setMemberStatus: (id: string, isActive: boolean) =>
    apiClient.patch<ApiResponse<OrganizationMemberItem>>(`/saas/members/${id}/status`, { isActive }).then((r) => r.data),
  getRolePermissions: () =>
    apiClient.get<ApiResponse<RolePermissionItem[]>>('/saas/permissions').then((r) => r.data),

  getPlans: () =>
    apiClient.get<ApiResponse<SubscriptionPlanItem[]>>('/saas/plans').then((r) => r.data),
  getSubscription: () =>
    apiClient.get<ApiResponse<OrganizationSubscriptionItem>>('/saas/subscription').then((r) => r.data),
  selectPlan: (planId: string, autoRenew = true) =>
    apiClient.post<ApiResponse<OrganizationSubscriptionItem>>('/saas/subscription/select-plan', { planId, autoRenew }).then((r) => r.data),

  getAuditLogs: (page = 1, pageSize = 20, search?: string) =>
    apiClient.get<ApiResponse<PagedResponse<AuditLogItem>>>(
      `/saas/audit-logs?page=${page}&pageSize=${pageSize}${search ? `&search=${encodeURIComponent(search)}` : ''}`
    ).then((r) => r.data),

  changePassword: (currentPassword: string, newPassword: string) =>
    apiClient.post<ApiResponse<null>>('/auth/change-password', { currentPassword, newPassword }).then((r) => r.data),

  getSettings: () =>
    apiClient.get<ApiResponse<OrganizationSettingItem>>('/saas/settings').then((r) => r.data),
  saveSettings: (payload: OrganizationSettingItem) =>
    apiClient.put<ApiResponse<OrganizationSettingItem>>('/saas/settings', payload).then((r) => r.data),
  getTemplates: () =>
    apiClient.get<ApiResponse<NotificationTemplateItem[]>>('/saas/templates').then((r) => r.data),
  saveTemplate: (payload: { templateKey: string; channel: string; subject: string; bodyTemplate: string }) =>
    apiClient.post<ApiResponse<NotificationTemplateItem>>('/saas/templates', payload).then((r) => r.data),
  getApiKeys: () =>
    apiClient.get<ApiResponse<OrganizationApiKeyItem[]>>('/saas/api-keys').then((r) => r.data),
  createApiKey: (payload: { name: string; scopesCsv: string; expiresAtUtc?: string }) =>
    apiClient.post<ApiResponse<CreatedApiKeyResult>>('/saas/api-keys', payload).then((r) => r.data),
  revokeApiKey: (id: string) =>
    apiClient.post<ApiResponse<null>>(`/saas/api-keys/${id}/revoke`, {}).then((r) => r.data),
  getWebhooks: () =>
    apiClient.get<ApiResponse<OrganizationWebhookItem[]>>('/saas/webhooks').then((r) => r.data),
  createWebhook: (payload: { name: string; targetUrl: string; eventsCsv: string }) =>
    apiClient.post<ApiResponse<OrganizationWebhookItem>>('/saas/webhooks', payload).then((r) => r.data),
  setWebhookStatus: (id: string, active: boolean) =>
    apiClient.patch<ApiResponse<OrganizationWebhookItem>>(`/saas/webhooks/${id}/status?active=${active}`, {}).then((r) => r.data),
  getUsage: () =>
    apiClient.get<ApiResponse<OrganizationUsageItem>>('/saas/usage').then((r) => r.data),
  getSessions: () =>
    apiClient.get<ApiResponse<UserSessionLogItem[]>>('/saas/sessions').then((r) => r.data),
  sendTestEmail: (toEmail: string) =>
    apiClient.post<ApiResponse<EmailDeliveryLogItem>>('/saas/email/test', { toEmail }).then((r) => r.data),
  getEmailLogs: () =>
    apiClient.get<ApiResponse<EmailDeliveryLogItem[]>>('/saas/email/logs').then((r) => r.data),
};

export interface OrganizationSettingItem {
  invoicePrefix: string;
  fiscalYearStartMonth: number;
  allowAutoNumbering: boolean;
  smtpHost?: string | null;
  smtpPort?: number | null;
  smtpUsername?: string | null;
  smtpPassword?: string | null;
  hasSmtpPassword?: boolean;
  smtpUseSsl: boolean;
  senderName?: string | null;
  senderEmail?: string | null;
  isEmailConfigured: boolean;
  smsProvider?: string | null;
  isSmsConfigured: boolean;
  whatsAppProvider?: string | null;
  isWhatsAppConfigured: boolean;
}

export interface EmailDeliveryLogItem {
  id: string;
  recipientEmail: string;
  subject: string;
  bodyPreview: string;
  attachmentName?: string | null;
  relatedModule: string;
  relatedEntityId?: string | null;
  status: string;
  errorMessage?: string | null;
  sentAtUtc: string;
}

export interface NotificationTemplateItem {
  id: string;
  templateKey: string;
  channel: string;
  subject: string;
  bodyTemplate: string;
  isActive: boolean;
}

export interface OrganizationApiKeyItem {
  id: string;
  name: string;
  keyPrefix: string;
  scopesCsv: string;
  isActive: boolean;
  expiresAtUtc?: string | null;
  lastUsedAtUtc?: string | null;
  createdAtUtc: string;
}

export interface CreatedApiKeyResult {
  apiKey: OrganizationApiKeyItem;
  plaintextKey: string;
}

export interface OrganizationWebhookItem {
  id: string;
  name: string;
  targetUrl: string;
  eventsCsv: string;
  isActive: boolean;
  lastTriggeredAtUtc?: string | null;
  createdAtUtc: string;
}

export interface OrganizationUsageItem {
  planName: string;
  subscriptionStatus: string;
  activeUsers: number;
  maxUsers: number;
  activeBranches: number;
  maxBranches: number;
  trialDaysRemaining?: number | null;
}

export interface UserSessionLogItem {
  id: string;
  userId: string;
  userEmail: string;
  ipAddress: string;
  userAgent: string;
  status: string;
  loggedInAtUtc: string;
}
