import React from 'react';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { ThemeProvider } from '../context/ThemeContext';
import { ToastProvider } from '../context/ToastContext';
import { AuthProvider, useAuth } from '../context/AuthContext';
import { OrganizationsPage } from '../pages/OrganizationsPage';
import { ConnectionStatusBadge } from '../components/common/ConnectionStatusBadge';
import { authService } from '../api/services/authService';
import { organizationService } from '../api/services/organizationService';
import { healthService } from '../api/services/healthService';
import { tokenStorage } from '../api/apiClient';

function createDeferred<T>() {
  let resolve!: (value: T | PromiseLike<T>) => void;
  let reject!: (reason?: unknown) => void;
  const promise = new Promise<T>((res, rej) => {
    resolve = res;
    reject = rej;
  });
  return { promise, resolve, reject };
}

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

describe('Phase 8.10.1 Organizations Synchronization & ConnectionStatusBadge', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
    tokenStorage.clearTokens();
    localStorage.clear();
    sessionStorage.clear();
  });

  it('1. Fetched organizations remain visible when context briefly changes to a new empty array', async () => {
    const fetchDeferred = createDeferred<Awaited<ReturnType<typeof organizationService.getUserOrganizations>>>();
    const loginDeferred = createDeferred<Awaited<ReturnType<typeof authService.login>>>();

    vi.spyOn(organizationService, 'getUserOrganizations').mockReturnValueOnce(fetchDeferred.promise);
    vi.spyOn(authService, 'login').mockReturnValueOnce(loginDeferred.promise);

    const Harness = () => {
      const { login } = useAuth();
      return (
        <>
          <button onClick={() => void login({ email: 'race@bizflow.test', password: 'Password123!' })}>
            Sign In
          </button>
          <OrganizationsPage />
        </>
      );
    };

    renderWithProviders(<Harness />);

    await waitFor(() => {
      expect(organizationService.getUserOrganizations).toHaveBeenCalledTimes(1);
    });

    // Fetched organizations resolve first
    fetchDeferred.resolve({
      success: true,
      data: [
        { organizationId: 'org-a', organizationName: 'Alpha Motors', organizationSlug: 'alpha-motors', role: 'Owner' },
        { organizationId: 'org-b', organizationName: 'Beta Logistics', organizationSlug: 'beta-logistics', role: 'Admin' },
      ],
      message: 'OK',
      errors: null,
    });

    await waitFor(() => {
      expect(screen.getByRole('heading', { name: 'Alpha Motors' })).toBeInTheDocument();
      expect(screen.getByRole('heading', { name: 'Beta Logistics' })).toBeInTheDocument();
    });

    // Login resolves afterwards with a transient empty availableOrganizations array
    fireEvent.click(screen.getByRole('button', { name: /Sign In/i }));
    loginDeferred.resolve({
      success: true,
      data: {
        requiresOrganizationSelection: false,
        accessToken: 'jwt-alpha',
        refreshToken: 'refresh-alpha',
        accessTokenExpiresAtUtc: '2026-12-03T18:00:00Z',
        refreshTokenExpiresAtUtc: '2026-12-10T18:00:00Z',
        user: { id: 'u1', email: 'race@bizflow.test', fullName: 'Race User', isPlatformAdmin: false },
        activeOrganization: { id: 'org-a', name: 'Alpha Motors', slug: 'alpha-motors', role: 'Owner' },
        availableOrganizations: [],
      },
      message: 'OK',
      errors: null,
    });

    await waitFor(() => {
      expect(screen.getByText('Active Workspace')).toBeInTheDocument();
    });

    // Fetched organizations must remain visible despite transient [] in AuthContext
    expect(screen.getByRole('heading', { name: 'Alpha Motors' })).toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Beta Logistics' })).toBeInTheDocument();
  });

  it('2 & 5. Authoritative context update removes an organization while keeping active org and role consistent', async () => {
    vi.spyOn(organizationService, 'getUserOrganizations')
      .mockResolvedValueOnce({
        success: true,
        data: [
          { organizationId: 'org-a', organizationName: 'Alpha Motors', organizationSlug: 'alpha-motors', role: 'Owner' },
          { organizationId: 'org-b', organizationName: 'Beta Logistics', organizationSlug: 'beta-logistics', role: 'Admin' },
        ],
        message: 'OK',
        errors: null,
      })
      .mockResolvedValueOnce({
        success: true,
        data: [
          { organizationId: 'org-a', organizationName: 'Alpha Motors', organizationSlug: 'alpha-motors', role: 'Owner' },
        ],
        message: 'OK',
        errors: null,
      });

    vi.spyOn(authService, 'login').mockResolvedValueOnce({
      success: true,
      data: {
        requiresOrganizationSelection: false,
        accessToken: 'jwt-a',
        refreshToken: 'refresh-a',
        accessTokenExpiresAtUtc: '2026-12-03T18:00:00Z',
        refreshTokenExpiresAtUtc: '2026-12-10T18:00:00Z',
        user: { id: 'u2', email: 'auth@bizflow.test', fullName: 'Auth User', isPlatformAdmin: false },
        activeOrganization: { id: 'org-a', name: 'Alpha Motors', slug: 'alpha-motors', role: 'Owner' },
        availableOrganizations: [
          { organizationId: 'org-a', organizationName: 'Alpha Motors', organizationSlug: 'alpha-motors', role: 'Owner' },
          { organizationId: 'org-b', organizationName: 'Beta Logistics', organizationSlug: 'beta-logistics', role: 'Admin' },
        ],
      },
      message: 'OK',
      errors: null,
    });

    const Harness = () => {
      const { login, refreshAvailableOrganizations } = useAuth();
      return (
        <>
          <button onClick={() => void login({ email: 'auth@bizflow.test', password: 'Password123!' })}>
            Sign In
          </button>
          <button onClick={() => void refreshAvailableOrganizations()}>Authoritative Sync</button>
          <OrganizationsPage />
        </>
      );
    };

    renderWithProviders(<Harness />);
    fireEvent.click(screen.getByRole('button', { name: /Sign In/i }));

    await waitFor(() => {
      expect(screen.getByRole('heading', { name: 'Beta Logistics' })).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole('button', { name: /Authoritative Sync/i }));

    await waitFor(() => {
      expect(screen.queryByRole('heading', { name: 'Beta Logistics' })).not.toBeInTheDocument();
    });

    expect(screen.getByRole('heading', { name: 'Alpha Motors' })).toBeInTheDocument();
    expect(screen.getByText('Active Workspace')).toBeInTheDocument();
    expect(screen.getByText('Owner')).toBeInTheDocument();
  });

  it('3. Stale asynchronous fetch response cannot restore an organization removed by a newer authoritative update', async () => {
    const staleFetchDeferred = createDeferred<Awaited<ReturnType<typeof organizationService.getUserOrganizations>>>();
    const authoritativeDeferred = createDeferred<Awaited<ReturnType<typeof organizationService.getUserOrganizations>>>();

    vi.spyOn(organizationService, 'getUserOrganizations')
      .mockReturnValueOnce(staleFetchDeferred.promise)
      .mockReturnValueOnce(authoritativeDeferred.promise);

    vi.spyOn(authService, 'login').mockResolvedValueOnce({
      success: true,
      data: {
        requiresOrganizationSelection: false,
        accessToken: 'jwt-stale',
        refreshToken: 'refresh-stale',
        accessTokenExpiresAtUtc: '2026-12-03T18:00:00Z',
        refreshTokenExpiresAtUtc: '2026-12-10T18:00:00Z',
        user: { id: 'u3', email: 'stale@bizflow.test', fullName: 'Stale User', isPlatformAdmin: false },
        activeOrganization: { id: 'org-a', name: 'Alpha Motors', slug: 'alpha-motors', role: 'Owner' },
        availableOrganizations: [
          { organizationId: 'org-a', organizationName: 'Alpha Motors', organizationSlug: 'alpha-motors', role: 'Owner' },
          { organizationId: 'org-b', organizationName: 'Beta Logistics', organizationSlug: 'beta-logistics', role: 'Admin' },
        ],
      },
      message: 'OK',
      errors: null,
    });

    const Harness = () => {
      const { login, refreshAvailableOrganizations } = useAuth();
      return (
        <>
          <button onClick={() => void login({ email: 'stale@bizflow.test', password: 'Password123!' })}>
            Sign In
          </button>
          <button onClick={() => void refreshAvailableOrganizations()}>Authoritative Removal</button>
          <OrganizationsPage />
        </>
      );
    };

    renderWithProviders(<Harness />);
    fireEvent.click(screen.getByRole('button', { name: /Sign In/i }));

    await waitFor(() => {
      expect(organizationService.getUserOrganizations).toHaveBeenCalledTimes(1);
    });

    // Newer authoritative update completes BEFORE the initial fetch resolves
    fireEvent.click(screen.getByRole('button', { name: /Authoritative Removal/i }));
    authoritativeDeferred.resolve({
      success: true,
      data: [
        { organizationId: 'org-a', organizationName: 'Alpha Motors', organizationSlug: 'alpha-motors', role: 'Owner' },
      ],
      message: 'OK',
      errors: null,
    });

    await waitFor(() => {
      expect(screen.queryByRole('heading', { name: 'Beta Logistics' })).not.toBeInTheDocument();
    });

    // Now the stale initial fetch resolves with Beta Logistics still present
    staleFetchDeferred.resolve({
      success: true,
      data: [
        { organizationId: 'org-a', organizationName: 'Alpha Motors', organizationSlug: 'alpha-motors', role: 'Owner' },
        { organizationId: 'org-b', organizationName: 'Beta Logistics', organizationSlug: 'beta-logistics', role: 'Admin' },
      ],
      message: 'OK',
      errors: null,
    });

    await waitFor(() => {
      expect(screen.getByRole('heading', { name: 'Alpha Motors' })).toBeInTheDocument();
    });
    expect(screen.queryByRole('heading', { name: 'Beta Logistics' })).not.toBeInTheDocument();
  });

  it('4. Duplicate organizations are deduplicated and rendered only once', async () => {
    vi.spyOn(organizationService, 'getUserOrganizations').mockResolvedValueOnce({
      success: true,
      data: [
        { organizationId: 'org-a', organizationName: 'Alpha Motors', organizationSlug: 'alpha-motors', role: 'Owner' },
        { organizationId: 'org-a', organizationName: 'Alpha Motors', organizationSlug: 'alpha-motors', role: 'Owner' },
      ],
      message: 'OK',
      errors: null,
    });

    renderWithProviders(<OrganizationsPage />);

    await waitFor(() => {
      expect(screen.getAllByRole('heading', { name: 'Alpha Motors' })).toHaveLength(1);
    });
  });

  it('6. ConnectionStatusBadge displays Connected and never exposes hardcoded localhost URL', async () => {
    vi.spyOn(healthService, 'getHealthReport').mockResolvedValueOnce({
      success: true,
      data: {
        status: 'Healthy',
        environment: 'Production',
        totalDurationMs: 4,
        timestamp: '2026-12-03T18:00:00Z',
        checks: [],
      },
      message: 'OK',
      errors: null,
    });

    renderWithProviders(<ConnectionStatusBadge />);

    await waitFor(() => {
      expect(screen.getByText(/API Online/i)).toBeInTheDocument();
    });

    fireEvent.click(screen.getByTitle(/Click to view API & Database Health details/i));

    expect(screen.getByText('Connected')).toBeInTheDocument();
    expect(screen.queryByText(/localhost:5000/i)).not.toBeInTheDocument();
  });
});
