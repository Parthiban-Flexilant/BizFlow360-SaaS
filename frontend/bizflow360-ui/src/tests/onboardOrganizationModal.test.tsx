import { describe, it, expect, beforeEach, vi } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { ThemeProvider } from '../context/ThemeContext';
import { ToastProvider } from '../context/ToastContext';
import { AuthProvider, useAuth } from '../context/AuthContext';
import { OnboardOrganizationModal } from '../components/auth/OnboardOrganizationModal';
import { authService } from '../api/services/authService';
import { organizationService } from '../api/services/organizationService';
import { BusinessType } from '../api/types';
import { tokenStorage } from '../api/apiClient';

const renderWithProviders = (ui: React.ReactElement) => {
  return render(
    <ThemeProvider>
      <ToastProvider>
        <AuthProvider>
          <MemoryRouter>{ui}</MemoryRouter>
        </AuthProvider>
      </ToastProvider>
    </ThemeProvider>
  );
};

describe('OnboardOrganizationModal Redesign (Phase 8.4)', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
    tokenStorage.clearTokens();
    localStorage.clear();
    sessionStorage.clear();
  });

  it('renders branding, supported fields, BusinessType options, and automatic HQ branch info', () => {
    renderWithProviders(<OnboardOrganizationModal isOpen={true} canDismiss={true} />);

    expect(screen.getByText('BizFlow360')).toBeInTheDocument();
    expect(screen.getByText('Create Your Workspace')).toBeInTheDocument();
    expect(screen.getByText('Set up your business workspace to get started.')).toBeInTheDocument();

    expect(screen.getByLabelText(/Organization Name/i)).toBeInTheDocument();
    expect(screen.getByLabelText(/Organization Slug/i)).toBeInTheDocument();
    expect(screen.getByLabelText(/Business Type/i)).toBeInTheDocument();
    expect(screen.getByLabelText(/Business Email/i)).toBeInTheDocument();
    expect(screen.getByLabelText(/Phone Number/i)).toBeInTheDocument();
    expect(screen.getByLabelText(/Tax Number/i)).toBeInTheDocument();
    expect(screen.getByLabelText(/Currency/i)).toBeInTheDocument();
    expect(screen.getByLabelText(/Time Zone/i)).toBeInTheDocument();

    // No manual branch inputs
    expect(screen.queryByLabelText(/Branch Name/i)).not.toBeInTheDocument();
    expect(screen.queryByLabelText(/Branch Code/i)).not.toBeInTheDocument();

    expect(screen.getByText(/Headquarters \(HQ\)/i)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: /Create Workspace/i })).toBeInTheDocument();
  });

  it('validates required organization name and slug before calling API', async () => {
    const onboardSpy = vi.spyOn(authService, 'onboardOrganization');
    renderWithProviders(<OnboardOrganizationModal isOpen={true} />);

    fireEvent.click(screen.getByRole('button', { name: /Create Workspace/i }));

    await waitFor(() => {
      const alerts = screen.getAllByRole('alert');
      expect(alerts.some((el) => el.textContent?.includes('Organization name is required.'))).toBe(true);
    });

    fireEvent.change(screen.getByLabelText(/Organization Name/i), { target: { value: 'Gamma' } });
    fireEvent.change(screen.getByLabelText(/Organization Slug/i), { target: { value: '' } });
    fireEvent.click(screen.getByRole('button', { name: /Create Workspace/i }));

    await waitFor(() => {
      const alerts = screen.getAllByRole('alert');
      expect(alerts.some((el) => el.textContent?.includes('Organization slug is required.'))).toBe(true);
    });

    expect(onboardSpy).not.toHaveBeenCalled();
  });

  it('validates slug regex and preserves BusinessType numeric enum mapping', async () => {
    const onboardSpy = vi.spyOn(authService, 'onboardOrganization');
    renderWithProviders(<OnboardOrganizationModal isOpen={true} />);

    fireEvent.change(screen.getByLabelText(/Organization Name/i), { target: { value: 'Gamma Retail' } });
    fireEvent.change(screen.getByLabelText(/Organization Slug/i), { target: { value: 'Invalid Slug!' } });
    fireEvent.click(screen.getByRole('button', { name: /Create Workspace/i }));

    await waitFor(() => {
      const alerts = screen.getAllByRole('alert');
      expect(alerts.some((el) => el.textContent?.includes('lowercase alphanumeric characters and hyphens'))).toBe(true);
    });
    expect(onboardSpy).not.toHaveBeenCalled();

    const selectEl = screen.getByLabelText(/Business Type/i) as HTMLSelectElement;
    const optionValues = Array.from(selectEl.options).map((o) => Number(o.value));
    expect(optionValues).toEqual([1, 2, 3, 4, 5, 6, 7, 8, 99]);
  });

  it('prevents duplicate submissions, displays loading/disabled states, and triggers selectOrganization on success', async () => {
    tokenStorage.setTokens({
      accessToken: 'unscoped-jwt',
      refreshToken: 'unscoped-refresh',
      activeOrganizationId: null,
    });

    let resolveOnboard!: (val: Awaited<ReturnType<typeof authService.onboardOrganization>>) => void;
    const onboardSpy = vi.spyOn(authService, 'onboardOrganization').mockImplementationOnce(
      () =>
        new Promise((resolve) => {
          resolveOnboard = resolve;
        })
    );

    const selectSpy = vi.spyOn(authService, 'selectOrganization').mockResolvedValueOnce({
      success: true,
      data: {
        accessToken: 'gamma-scoped-jwt',
        refreshToken: 'gamma-scoped-refresh',
        accessTokenExpiresAtUtc: '2026-12-03T18:00:00Z',
        refreshTokenExpiresAtUtc: '2026-12-10T18:00:00Z',
        user: { id: 'u1', email: 'onboard@bizflow-e2e.test', fullName: 'Sam Onboard', isPlatformAdmin: false },
        selectedOrganization: { id: 'org-gamma', name: 'E2E Gamma Retail', slug: 'e2e-gamma-retail', role: 'Owner' },
      },
      message: 'Selected',
      errors: null,
    });

    vi.spyOn(organizationService, 'getUserOrganizations').mockResolvedValueOnce({
      success: true,
      data: [{ organizationId: 'org-gamma', organizationName: 'E2E Gamma Retail', organizationSlug: 'e2e-gamma-retail', role: 'Owner' }],
      message: 'OK',
      errors: null,
    });

    const onCloseSpy = vi.fn();
    const Harness = () => {
      const { activeOrganization } = useAuth();
      return (
        <>
          <span data-testid="active-org">{activeOrganization?.name ?? 'None'}</span>
          <OnboardOrganizationModal isOpen={true} onClose={onCloseSpy} />
        </>
      );
    };

    renderWithProviders(<Harness />);

    fireEvent.change(screen.getByLabelText(/Organization Name/i), { target: { value: 'E2E Gamma Retail' } });
    fireEvent.change(screen.getByLabelText(/Business Type/i), { target: { value: String(BusinessType.Retail) } });

    const submitBtn = screen.getByRole('button', { name: /Create Workspace/i });
    fireEvent.click(submitBtn);
    fireEvent.click(submitBtn);

    expect(onboardSpy).toHaveBeenCalledTimes(1);
    expect(submitBtn).toBeDisabled();

    // Active organization must NOT be updated prematurely before API + selectOrganization succeed
    expect(screen.getByTestId('active-org')).toHaveTextContent('None');

    resolveOnboard({
      success: true,
      data: {
        organizationId: 'org-gamma',
        name: 'E2E Gamma Retail',
        slug: 'e2e-gamma-retail',
        mainBranchId: 'br-hq',
        ownerMembershipId: 'mem-owner',
      },
      message: 'Created',
      errors: null,
    });

    await waitFor(() => {
      expect(selectSpy).toHaveBeenCalledWith({
        organizationId: 'org-gamma',
        currentRefreshToken: 'unscoped-refresh',
      });
      expect(screen.getByTestId('active-org')).toHaveTextContent('E2E Gamma Retail');
    });

    expect(tokenStorage.getAccessToken()).toBe('gamma-scoped-jwt');
    expect(tokenStorage.getRefreshToken()).toBe('gamma-scoped-refresh');
    expect(onCloseSpy).toHaveBeenCalledTimes(1);
    expect(localStorage.length).toBe(0);
    expect(sessionStorage.length).toBe(0);
  });

  it('displays API error and preserves unscoped tokens when onboarding fails', async () => {
    tokenStorage.setTokens({
      accessToken: 'unscoped-jwt',
      refreshToken: 'unscoped-refresh',
      activeOrganizationId: null,
    });

    vi.spyOn(authService, 'onboardOrganization').mockRejectedValueOnce(
      new Error('Organization slug is already taken.')
    );
    const selectSpy = vi.spyOn(authService, 'selectOrganization');

    renderWithProviders(<OnboardOrganizationModal isOpen={true} />);

    fireEvent.change(screen.getByLabelText(/Organization Name/i), { target: { value: 'Duplicate Org' } });
    fireEvent.click(screen.getByRole('button', { name: /Create Workspace/i }));

    await waitFor(() => {
      const alerts = screen.getAllByRole('alert');
      expect(alerts.some((el) => el.textContent?.includes('Organization slug is already taken.'))).toBe(true);
    });

    expect(selectSpy).not.toHaveBeenCalled();
    expect(tokenStorage.getRefreshToken()).toBe('unscoped-refresh');
    expect(tokenStorage.getActiveOrganizationId()).toBeNull();
  });
});
