import { describe, it, expect, beforeEach, vi } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { ThemeProvider } from '../context/ThemeContext';
import { ToastProvider } from '../context/ToastContext';
import { AuthProvider } from '../context/AuthContext';
import { SaasAdminPage } from '../pages/SaasAdminPage';
import { coreSaasService } from '../api/services/coreSaasService';

describe('Core SaaS Workspace Administration', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it('loads profile, team, subscription plans, and audit logs', async () => {
    vi.spyOn(coreSaasService, 'getOrganizationProfile').mockResolvedValue({
      success: true,
      data: {
        id: 'org-1',
        name: 'Acme Holdings',
        slug: 'acme-holdings',
        businessType: 1,
        status: 'Active',
        currency: 'USD',
        timeZone: 'UTC',
      },
      message: 'OK',
      errors: null,
    });
    vi.spyOn(coreSaasService, 'getMembers').mockResolvedValue({
      success: true,
      data: [
        { id: 'm1', userId: 'u1', fullName: 'Owner User', email: 'owner@acme.test', role: 1, isActive: true, joinedAtUtc: '2026-12-09T00:00:00Z' },
      ],
      message: 'OK',
      errors: null,
    });
    vi.spyOn(coreSaasService, 'getRolePermissions').mockResolvedValue({
      success: true,
      data: [{ role: 1, roleName: 'Owner', permissions: ['org.manage'] }],
      message: 'OK',
      errors: null,
    });
    vi.spyOn(coreSaasService, 'getPlans').mockResolvedValue({
      success: true,
      data: [
        { id: 'p1', code: 'ENTERPRISE', name: 'Enterprise', monthlyPrice: 199, annualPrice: 1990, maxUsers: 250, maxBranches: 50, includedModules: ['Garage', 'Tuition'] },
      ],
      message: 'OK',
      errors: null,
    });
    vi.spyOn(coreSaasService, 'getSubscription').mockResolvedValue({
      success: true,
      data: { id: 's1', planId: 'p1', planCode: 'ENTERPRISE', planName: 'Enterprise', status: 'Trial', startsAtUtc: '2026-12-09T00:00:00Z', autoRenew: true, includedModules: ['Garage', 'Tuition'] },
      message: 'OK',
      errors: null,
    });
    vi.spyOn(coreSaasService, 'getAuditLogs').mockResolvedValue({
      success: true,
      data: { items: [], totalCount: 0, page: 1, pageSize: 25, totalPages: 0 },
      message: 'OK',
      errors: null,
    });
    vi.spyOn(coreSaasService, 'getSettings').mockResolvedValue({
      success: true,
      data: {
        invoicePrefix: 'BF',
        fiscalYearStartMonth: 4,
        allowAutoNumbering: true,
        smtpUseSsl: true,
        hasSmtpPassword: false,
        isEmailConfigured: false,
        isSmsConfigured: false,
        isWhatsAppConfigured: false,
      },
      message: 'OK',
      errors: null,
    });
    vi.spyOn(coreSaasService, 'getTemplates').mockResolvedValue({ success: true, data: [], message: 'OK', errors: null });
    vi.spyOn(coreSaasService, 'getUsage').mockResolvedValue({
      success: true,
      data: { planName: 'Enterprise', subscriptionStatus: 'Trial', activeUsers: 1, maxUsers: 250, activeBranches: 1, maxBranches: 50, trialDaysRemaining: 14 },
      message: 'OK',
      errors: null,
    });
    vi.spyOn(coreSaasService, 'getSessions').mockResolvedValue({ success: true, data: [], message: 'OK', errors: null });
    vi.spyOn(coreSaasService, 'getApiKeys').mockResolvedValue({ success: true, data: [], message: 'OK', errors: null });
    vi.spyOn(coreSaasService, 'getWebhooks').mockResolvedValue({ success: true, data: [], message: 'OK', errors: null });

    render(
      <ThemeProvider>
        <ToastProvider>
          <AuthProvider>
            <MemoryRouter>
              <SaasAdminPage />
            </MemoryRouter>
          </AuthProvider>
        </ToastProvider>
      </ThemeProvider>
    );

    await waitFor(() => expect(screen.getByDisplayValue('Acme Holdings')).toBeInTheDocument());
    fireEvent.click(screen.getByRole('button', { name: /Team & Roles/i }));
    expect(screen.getByText('Owner User')).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: /Subscription & Modules/i }));
    expect(screen.getByText('Enterprise Plan')).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: /Settings & Comms/i }));
    expect(screen.getByDisplayValue('BF')).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: /Usage, API & Sessions/i }));
    expect(screen.getByText(/1 \/ 250/)).toBeInTheDocument();
  });
});
