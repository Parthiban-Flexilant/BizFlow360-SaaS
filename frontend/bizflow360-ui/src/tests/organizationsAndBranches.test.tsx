import { describe, it, expect, beforeEach, vi } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { MemoryRouter, Routes, Route } from 'react-router-dom';
import { ThemeProvider } from '../context/ThemeContext';
import { ToastProvider } from '../context/ToastContext';
import { AuthProvider, useAuth } from '../context/AuthContext';
import { OrganizationsPage } from '../pages/OrganizationsPage';
import { BranchesPage } from '../pages/BranchesPage';
import { authService } from '../api/services/authService';
import { organizationService } from '../api/services/organizationService';
import { tokenStorage } from '../api/apiClient';

const renderWithProviders = (ui: React.ReactElement, initialEntries = ['/']) => {
  return render(
    <ThemeProvider>
      <ToastProvider>
        <AuthProvider>
          <MemoryRouter initialEntries={initialEntries}>{ui}</MemoryRouter>
        </AuthProvider>
      </ToastProvider>
    </ThemeProvider>
  );
};

describe('OrganizationsPage & BranchesPage Redesign (Phase 8.6)', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
    tokenStorage.clearTokens();
    localStorage.clear();
    sessionStorage.clear();
  });

  it('OrganizationsPage shows loading state, renders real DTOs, highlights active workspace, and switches workspace', async () => {
    let resolveOrgs!: (val: Awaited<ReturnType<typeof organizationService.getUserOrganizations>>) => void;
    vi.spyOn(organizationService, 'getUserOrganizations').mockImplementationOnce(
      () =>
        new Promise((resolve) => {
          resolveOrgs = resolve;
        })
    );

    vi.spyOn(authService, 'login').mockResolvedValueOnce({
      success: true,
      data: {
        requiresOrganizationSelection: false,
        accessToken: 'alpha-jwt',
        refreshToken: 'alpha-refresh',
        accessTokenExpiresAtUtc: '2026-12-03T18:00:00Z',
        refreshTokenExpiresAtUtc: '2026-12-10T18:00:00Z',
        user: { id: 'u1', email: 'multi@bizflow-e2e.test', fullName: 'Taylor Multi', isPlatformAdmin: false },
        activeOrganization: { id: 'org-a', name: 'E2E Alpha Motors', slug: 'e2e-alpha-motors', role: 'Admin' },
        availableOrganizations: [],
      },
      message: 'OK',
      errors: null,
    });

    const selectSpy = vi.spyOn(authService, 'selectOrganization').mockResolvedValueOnce({
      success: true,
      data: {
        accessToken: 'beta-jwt',
        refreshToken: 'beta-refresh',
        accessTokenExpiresAtUtc: '2026-12-03T18:00:00Z',
        refreshTokenExpiresAtUtc: '2026-12-10T18:00:00Z',
        user: { id: 'u1', email: 'multi@bizflow-e2e.test', fullName: 'Taylor Multi', isPlatformAdmin: false },
        selectedOrganization: { id: 'org-b', name: 'E2E Beta Logistics', slug: 'e2e-beta-logistics', role: 'Owner' },
      },
      message: 'Switched',
      errors: null,
    });

    const Harness = () => {
      const { login, activeOrganization } = useAuth();
      return (
        <>
          <span data-testid="active-org">{activeOrganization?.name ?? 'None'}</span>
          <button onClick={() => login({ email: 'multi@bizflow-e2e.test', password: 'Password123!' })}>
            Sign In
          </button>
          <OrganizationsPage />
        </>
      );
    };

    renderWithProviders(<Harness />);

    expect(screen.getByText('Loading organizations...')).toBeInTheDocument();

    fireEvent.click(screen.getByText('Sign In'));
    await waitFor(() => expect(screen.getByTestId('active-org')).toHaveTextContent('E2E Alpha Motors'));

    resolveOrgs({
      success: true,
      data: [
        { organizationId: 'org-a', organizationName: 'E2E Alpha Motors', organizationSlug: 'e2e-alpha-motors', role: 'Admin' },
        { organizationId: 'org-b', organizationName: 'E2E Beta Logistics', organizationSlug: 'e2e-beta-logistics', role: 'Owner' },
      ],
      message: 'OK',
      errors: null,
    });

    await waitFor(() => {
      expect(screen.getByRole('heading', { name: 'E2E Alpha Motors' })).toBeInTheDocument();
      expect(screen.getByRole('heading', { name: 'E2E Beta Logistics' })).toBeInTheDocument();
    });

    expect(screen.getByText('/e2e-alpha-motors')).toBeInTheDocument();
    expect(screen.getByText('/e2e-beta-logistics')).toBeInTheDocument();
    expect(screen.getByText('Active Workspace')).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: /Switch Workspace/i }));

    await waitFor(() => {
      expect(selectSpy).toHaveBeenCalledWith({
        organizationId: 'org-b',
        currentRefreshToken: 'alpha-refresh',
      });
      expect(screen.getByTestId('active-org')).toHaveTextContent('E2E Beta Logistics');
    });

    expect(tokenStorage.getRefreshToken()).toBe('beta-refresh');
    expect(localStorage.length).toBe(0);
    expect(sessionStorage.length).toBe(0);
  });

  it('OrganizationsPage renders error state with Retry and empty state when zero organizations exist', async () => {
    const getOrgsSpy = vi
      .spyOn(organizationService, 'getUserOrganizations')
      .mockRejectedValueOnce(new Error('Network unavailable'))
      .mockResolvedValueOnce({
        success: true,
        data: [],
        message: 'OK',
        errors: null,
      });

    renderWithProviders(<OrganizationsPage />);

    await waitFor(() => {
      expect(screen.getByRole('alert')).toHaveTextContent('Network unavailable');
    });

    fireEvent.click(screen.getByRole('button', { name: /Retry/i }));

    await waitFor(() => {
      expect(getOrgsSpy).toHaveBeenCalledTimes(2);
      expect(screen.getByText('No organizations yet')).toBeInTheDocument();
    });
  });

  it('BranchesPage renders honest Coming Soon state with no fake branch data and valid navigation', async () => {
    renderWithProviders(
      <Routes>
        <Route path="/" element={<div>Dashboard Route</div>} />
        <Route path="/organizations" element={<div>Organizations Route</div>} />
        <Route path="/branches" element={<BranchesPage />} />
      </Routes>,
      ['/branches']
    );

    expect(screen.getByText('Branches')).toBeInTheDocument();
    expect(screen.getByText('Coming Soon')).toBeInTheDocument();
    expect(screen.getByText('Branch Management API Not Yet Available')).toBeInTheDocument();
    expect(screen.getByText(/Headquarters \(HQ\)/i)).toBeInTheDocument();

    // Ensure fake mock branches are completely absent
    expect(screen.queryByText('East Bay Express Service')).not.toBeInTheDocument();
    expect(screen.queryByText('West End Diagnostic Hub')).not.toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: /View Organizations/i }));
    await waitFor(() => {
      expect(screen.getByText('Organizations Route')).toBeInTheDocument();
    });
  });
});
