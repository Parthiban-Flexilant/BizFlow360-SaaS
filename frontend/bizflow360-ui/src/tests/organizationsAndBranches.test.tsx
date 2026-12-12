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
import { coreSaasService } from '../api/services/coreSaasService';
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

  it('BranchesPage loads real branches from API and supports creating a new branch', async () => {
    vi.spyOn(coreSaasService, 'getBranches').mockResolvedValue({
      success: true,
      data: [
        {
          id: 'b1',
          organizationId: 'org-a',
          name: 'Headquarters',
          branchCode: 'HQ',
          status: 'Active',
          isMainBranch: true,
          createdAtUtc: '2026-12-09T00:00:00Z',
        },
      ],
      message: 'OK',
      errors: null,
    });
    const createSpy = vi.spyOn(coreSaasService, 'createBranch').mockResolvedValueOnce({
      success: true,
      data: {
        id: 'b2',
        organizationId: 'org-a',
        name: 'South Hub',
        branchCode: 'SOUTH',
        status: 'Active',
        isMainBranch: false,
        createdAtUtc: '2026-12-09T00:00:00Z',
      },
      message: 'Created',
      errors: null,
    });

    renderWithProviders(
      <Routes>
        <Route path="/branches" element={<BranchesPage />} />
      </Routes>,
      ['/branches']
    );

    await waitFor(() => expect(screen.getByText('Headquarters')).toBeInTheDocument());
    expect(screen.getByText('Main HQ')).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: /Add Branch/i }));
    fireEvent.change(screen.getByLabelText(/Branch Name/i), { target: { value: 'South Hub' } });
    fireEvent.change(screen.getByLabelText(/Branch Code/i), { target: { value: 'SOUTH' } });
    fireEvent.click(screen.getByRole('button', { name: /Create Branch/i }));

    await waitFor(() => expect(createSpy).toHaveBeenCalledTimes(1));
  });
});
