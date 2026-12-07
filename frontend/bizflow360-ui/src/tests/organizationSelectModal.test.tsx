import { describe, it, expect, beforeEach, vi } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { ThemeProvider } from '../context/ThemeContext';
import { ToastProvider } from '../context/ToastContext';
import { AuthProvider, useAuth } from '../context/AuthContext';
import { OrganizationSelectModal } from '../components/auth/OrganizationSelectModal';
import { OnboardOrganizationModal } from '../components/auth/OnboardOrganizationModal';
import { authService } from '../api/services/authService';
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

const loginWithOrgs = async (orgs: Array<{ organizationId: string; organizationName: string; organizationSlug: string; role: string }>) => {
  vi.spyOn(authService, 'login').mockResolvedValueOnce({
    success: true,
    data: {
      requiresOrganizationSelection: orgs.length > 1,
      accessToken: 'unscoped-jwt',
      refreshToken: 'unscoped-refresh',
      accessTokenExpiresAtUtc: '2026-12-03T18:00:00Z',
      refreshTokenExpiresAtUtc: '2026-12-10T18:00:00Z',
      user: { id: 'u1', email: 'multi@bizflow-e2e.test', fullName: 'Taylor Multi', isPlatformAdmin: false },
      activeOrganization: null,
      availableOrganizations: orgs,
    },
    message: 'OK',
    errors: null,
  });
};

describe('OrganizationSelectModal Redesign (Phase 8.3)', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
    tokenStorage.clearTokens();
    localStorage.clear();
    sessionStorage.clear();
  });

  it('renders Choose Your Workspace heading and organization cards with exact DTO fields', async () => {
    await loginWithOrgs([
      { organizationId: 'org-a', organizationName: 'E2E Alpha Motors', organizationSlug: 'e2e-alpha-motors', role: 'Admin' },
      { organizationId: 'org-b', organizationName: 'E2E Beta Logistics', organizationSlug: 'e2e-beta-logistics', role: 'Owner' },
    ]);

    const Harness = () => {
      const { login, isOrgSelectorOpen } = useAuth();
      return (
        <>
          <button onClick={() => login({ email: 'multi@bizflow-e2e.test', password: 'Password123!' })}>
            Trigger Login
          </button>
          <OrganizationSelectModal isOpen={isOrgSelectorOpen} />
        </>
      );
    };

    renderWithProviders(<Harness />);
    fireEvent.click(screen.getByText('Trigger Login'));

    await waitFor(() => {
      expect(screen.getByText('Choose Your Workspace')).toBeInTheDocument();
      expect(screen.getByText('Select the organization you want to work with.')).toBeInTheDocument();
    });

    expect(screen.getByText('E2E Alpha Motors')).toBeInTheDocument();
    expect(screen.getByText('/e2e-alpha-motors')).toBeInTheDocument();
    expect(screen.getByText('Admin')).toBeInTheDocument();

    expect(screen.getByText('E2E Beta Logistics')).toBeInTheDocument();
    expect(screen.getByText('/e2e-beta-logistics')).toBeInTheDocument();
    expect(screen.getByText('Owner')).toBeInTheDocument();
  });

  it('prevents duplicate submissions, disables cards while selecting, and updates tokens on success', async () => {
    await loginWithOrgs([
      { organizationId: 'org-a', organizationName: 'E2E Alpha Motors', organizationSlug: 'e2e-alpha-motors', role: 'Admin' },
      { organizationId: 'org-b', organizationName: 'E2E Beta Logistics', organizationSlug: 'e2e-beta-logistics', role: 'Owner' },
    ]);

    let resolveSelect!: (val: Awaited<ReturnType<typeof authService.selectOrganization>>) => void;
    const selectSpy = vi.spyOn(authService, 'selectOrganization').mockImplementationOnce(
      () =>
        new Promise((resolve) => {
          resolveSelect = resolve;
        })
    );

    const onCloseSpy = vi.fn();
    const Harness = () => {
      const { login, isOrgSelectorOpen, activeOrganization } = useAuth();
      return (
        <>
          <span data-testid="active-org">{activeOrganization?.name ?? 'None'}</span>
          <button onClick={() => login({ email: 'multi@bizflow-e2e.test', password: 'Password123!' })}>
            Trigger Login
          </button>
          <OrganizationSelectModal isOpen={isOrgSelectorOpen} onClose={onCloseSpy} />
        </>
      );
    };

    renderWithProviders(<Harness />);
    fireEvent.click(screen.getByText('Trigger Login'));

    await waitFor(() => expect(screen.getByText('E2E Alpha Motors')).toBeInTheDocument());

    const alphaCard = screen.getByRole('button', { name: /E2E Alpha Motors/i });
    const betaCard = screen.getByRole('button', { name: /E2E Beta Logistics/i });

    fireEvent.click(alphaCard);
    fireEvent.click(alphaCard);
    fireEvent.click(betaCard);

    await waitFor(() => {
      expect(selectSpy).toHaveBeenCalledTimes(1);
    });
    expect(selectSpy).toHaveBeenCalledWith({
      organizationId: 'org-a',
      currentRefreshToken: 'unscoped-refresh',
    });

    await waitFor(() => {
      expect(alphaCard).toBeDisabled();
      expect(betaCard).toBeDisabled();
      expect(screen.getByText('Connecting...')).toBeInTheDocument();
    });

    resolveSelect({
      success: true,
      data: {
        accessToken: 'alpha-scoped-jwt',
        refreshToken: 'alpha-rotated-refresh',
        accessTokenExpiresAtUtc: '2026-12-03T18:00:00Z',
        refreshTokenExpiresAtUtc: '2026-12-10T18:00:00Z',
        user: { id: 'u1', email: 'multi@bizflow-e2e.test', fullName: 'Taylor Multi', isPlatformAdmin: false },
        selectedOrganization: { id: 'org-a', name: 'E2E Alpha Motors', slug: 'e2e-alpha-motors', role: 'Admin' },
      },
      message: 'Selected',
      errors: null,
    });

    await waitFor(() => {
      expect(screen.getByTestId('active-org')).toHaveTextContent('E2E Alpha Motors');
    });

    expect(tokenStorage.getAccessToken()).toBe('alpha-scoped-jwt');
    expect(tokenStorage.getRefreshToken()).toBe('alpha-rotated-refresh');
    expect(onCloseSpy).toHaveBeenCalledTimes(1);
    expect(localStorage.length).toBe(0);
    expect(sessionStorage.length).toBe(0);
  });

  it('displays API error and preserves existing tokens when selection fails', async () => {
    await loginWithOrgs([
      { organizationId: 'org-a', organizationName: 'E2E Alpha Motors', organizationSlug: 'e2e-alpha-motors', role: 'Admin' },
      { organizationId: 'org-b', organizationName: 'E2E Beta Logistics', organizationSlug: 'e2e-beta-logistics', role: 'Owner' },
    ]);

    vi.spyOn(authService, 'selectOrganization').mockRejectedValueOnce(
      new Error('Organization is suspended.')
    );

    const Harness = () => {
      const { login, isOrgSelectorOpen } = useAuth();
      return (
        <>
          <button onClick={() => login({ email: 'multi@bizflow-e2e.test', password: 'Password123!' })}>
            Trigger Login
          </button>
          <OrganizationSelectModal isOpen={isOrgSelectorOpen} />
        </>
      );
    };

    renderWithProviders(<Harness />);
    fireEvent.click(screen.getByText('Trigger Login'));

    await waitFor(() => expect(screen.getByText('E2E Alpha Motors')).toBeInTheDocument());

    fireEvent.click(screen.getByRole('button', { name: /E2E Alpha Motors/i }));

    await waitFor(() => {
      const alerts = screen.getAllByRole('alert');
      expect(alerts.some((el) => el.textContent?.includes('Organization is suspended.'))).toBe(true);
    });

    expect(tokenStorage.getRefreshToken()).toBe('unscoped-refresh');
    expect(tokenStorage.getActiveOrganizationId()).toBeNull();
  });

  it('preserves zero-organization onboarding modal flow unchanged', async () => {
    await loginWithOrgs([]);

    const Harness = () => {
      const { login, isOrgSelectorOpen, isOrgOnboardingOpen } = useAuth();
      return (
        <>
          <button onClick={() => login({ email: 'zero-org@bizflow-e2e.test', password: 'Password123!' })}>
            Trigger Zero Login
          </button>
          <OrganizationSelectModal isOpen={isOrgSelectorOpen} />
          <OnboardOrganizationModal isOpen={isOrgOnboardingOpen} />
        </>
      );
    };

    renderWithProviders(<Harness />);
    fireEvent.click(screen.getByText('Trigger Zero Login'));

    await waitFor(() => {
      expect(screen.getByText('Create Your Workspace')).toBeInTheDocument();
      expect(screen.queryByText('Choose Your Workspace')).not.toBeInTheDocument();
    });
  });
});
