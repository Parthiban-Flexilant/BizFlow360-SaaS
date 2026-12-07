import React from 'react';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { ThemeProvider } from '../context/ThemeContext';
import { ToastProvider } from '../context/ToastContext';
import { AuthProvider, useAuth } from '../context/AuthContext';
import { OrganizationsPage } from '../pages/OrganizationsPage';
import { authService } from '../api/services/authService';
import { organizationService } from '../api/services/organizationService';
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

describe('Phase 8.10.3 Organization Version Monotonicity', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
    tokenStorage.clearTokens();
    localStorage.clear();
    sessionStorage.clear();
  });

  it('1 & 2. Account A organizations clear immediately on logout and Account B login shows only Account B organizations', async () => {
    vi.spyOn(organizationService, 'getUserOrganizations').mockResolvedValueOnce({
      success: true,
      data: [
        { organizationId: 'org-a1', organizationName: 'Account A Motors', organizationSlug: 'a-motors', role: 'Owner' },
      ],
      message: 'OK',
      errors: null,
    });

    vi.spyOn(authService, 'login')
      .mockResolvedValueOnce({
        success: true,
        data: {
          requiresOrganizationSelection: false,
          accessToken: 'jwt-a',
          refreshToken: 'refresh-a',
          accessTokenExpiresAtUtc: '2026-12-04T12:00:00Z',
          refreshTokenExpiresAtUtc: '2026-12-11T12:00:00Z',
          user: { id: 'ua', email: 'a@bizflow.test', fullName: 'User A', isPlatformAdmin: false },
          activeOrganization: { id: 'org-a1', name: 'Account A Motors', slug: 'a-motors', role: 'Owner' },
          availableOrganizations: [
            { organizationId: 'org-a1', organizationName: 'Account A Motors', organizationSlug: 'a-motors', role: 'Owner' },
          ],
        },
        message: 'OK',
        errors: null,
      })
      .mockResolvedValueOnce({
        success: true,
        data: {
          requiresOrganizationSelection: false,
          accessToken: 'jwt-b',
          refreshToken: 'refresh-b',
          accessTokenExpiresAtUtc: '2026-12-04T12:00:00Z',
          refreshTokenExpiresAtUtc: '2026-12-11T12:00:00Z',
          user: { id: 'ub', email: 'b@bizflow.test', fullName: 'User B', isPlatformAdmin: false },
          activeOrganization: { id: 'org-b1', name: 'Account B Logistics', slug: 'b-logistics', role: 'Admin' },
          availableOrganizations: [
            { organizationId: 'org-b1', organizationName: 'Account B Logistics', organizationSlug: 'b-logistics', role: 'Admin' },
          ],
        },
        message: 'OK',
        errors: null,
      });

    vi.spyOn(authService, 'logout').mockResolvedValue({
      success: true,
      data: { isSuccess: true, message: 'Logged out' },
      message: 'OK',
      errors: null,
    });

    const Harness = () => {
      const { login, logout, organizationsVersion } = useAuth();
      return (
        <>
          <span data-testid="org-version">{organizationsVersion}</span>
          <button onClick={() => void login({ email: 'a@bizflow.test', password: 'Password123!' })}>
            Login A
          </button>
          <button onClick={() => void logout()}>Logout</button>
          <button onClick={() => void login({ email: 'b@bizflow.test', password: 'Password123!' })}>
            Login B
          </button>
          <OrganizationsPage />
        </>
      );
    };

    renderWithProviders(<Harness />);

    fireEvent.click(screen.getByRole('button', { name: 'Login A' }));
    await waitFor(() => {
      expect(screen.getByRole('heading', { name: 'Account A Motors' })).toBeInTheDocument();
    });
    const versionAfterA = Number(screen.getByTestId('org-version').textContent);
    expect(versionAfterA).toBeGreaterThan(0);

    fireEvent.click(screen.getByRole('button', { name: 'Logout' }));
    await waitFor(() => {
      expect(screen.queryByRole('heading', { name: 'Account A Motors' })).not.toBeInTheDocument();
      expect(screen.getByText('No organizations yet')).toBeInTheDocument();
    });
    const versionAfterLogout = Number(screen.getByTestId('org-version').textContent);
    expect(versionAfterLogout).toBeGreaterThan(versionAfterA);

    fireEvent.click(screen.getByRole('button', { name: 'Login B' }));
    await waitFor(() => {
      expect(screen.getByRole('heading', { name: 'Account B Logistics' })).toBeInTheDocument();
    });
    expect(screen.queryByRole('heading', { name: 'Account A Motors' })).not.toBeInTheDocument();
    expect(Number(screen.getByTestId('org-version').textContent)).toBeGreaterThan(versionAfterLogout);
  });

  it('3. Account B logs in with zero organizations and Account A organizations never reappear', async () => {
    vi.spyOn(organizationService, 'getUserOrganizations').mockResolvedValueOnce({
      success: true,
      data: [
        { organizationId: 'org-a1', organizationName: 'Account A Motors', organizationSlug: 'a-motors', role: 'Owner' },
      ],
      message: 'OK',
      errors: null,
    });

    vi.spyOn(authService, 'login')
      .mockResolvedValueOnce({
        success: true,
        data: {
          requiresOrganizationSelection: false,
          accessToken: 'jwt-a',
          refreshToken: 'refresh-a',
          accessTokenExpiresAtUtc: '2026-12-04T12:00:00Z',
          refreshTokenExpiresAtUtc: '2026-12-11T12:00:00Z',
          user: { id: 'ua', email: 'a@bizflow.test', fullName: 'User A', isPlatformAdmin: false },
          activeOrganization: { id: 'org-a1', name: 'Account A Motors', slug: 'a-motors', role: 'Owner' },
          availableOrganizations: [
            { organizationId: 'org-a1', organizationName: 'Account A Motors', organizationSlug: 'a-motors', role: 'Owner' },
          ],
        },
        message: 'OK',
        errors: null,
      })
      .mockResolvedValueOnce({
        success: true,
        data: {
          requiresOrganizationSelection: false,
          accessToken: 'jwt-b0',
          refreshToken: 'refresh-b0',
          accessTokenExpiresAtUtc: '2026-12-04T12:00:00Z',
          refreshTokenExpiresAtUtc: '2026-12-11T12:00:00Z',
          user: { id: 'ub0', email: 'b0@bizflow.test', fullName: 'User B Zero', isPlatformAdmin: false },
          activeOrganization: null,
          availableOrganizations: [],
        },
        message: 'OK',
        errors: null,
      });

    vi.spyOn(authService, 'logout').mockResolvedValue({
      success: true,
      data: { isSuccess: true, message: 'Logged out' },
      message: 'OK',
      errors: null,
    });

    const Harness = () => {
      const { login, logout } = useAuth();
      return (
        <>
          <button onClick={() => void login({ email: 'a@bizflow.test', password: 'Password123!' })}>
            Login A
          </button>
          <button onClick={() => void logout()}>Logout</button>
          <button onClick={() => void login({ email: 'b0@bizflow.test', password: 'Password123!' })}>
            Login B Zero
          </button>
          <OrganizationsPage />
        </>
      );
    };

    renderWithProviders(<Harness />);

    fireEvent.click(screen.getByRole('button', { name: 'Login A' }));
    await waitFor(() => {
      expect(screen.getByRole('heading', { name: 'Account A Motors' })).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole('button', { name: 'Logout' }));
    await waitFor(() => {
      expect(screen.getByText('No organizations yet')).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole('button', { name: 'Login B Zero' }));
    await waitFor(() => {
      expect(screen.getByText('No organizations yet')).toBeInTheDocument();
    });
    expect(screen.queryByRole('heading', { name: 'Account A Motors' })).not.toBeInTheDocument();
  });

  it('4. Stale pending fetch from Account A resolving after logout and Account B login cannot restore stale organizations', async () => {
    const staleFetchDeferred = createDeferred<Awaited<ReturnType<typeof organizationService.getUserOrganizations>>>();

    vi.spyOn(organizationService, 'getUserOrganizations').mockReturnValueOnce(staleFetchDeferred.promise);

    vi.spyOn(authService, 'login')
      .mockResolvedValueOnce({
        success: true,
        data: {
          requiresOrganizationSelection: false,
          accessToken: 'jwt-a',
          refreshToken: 'refresh-a',
          accessTokenExpiresAtUtc: '2026-12-04T12:00:00Z',
          refreshTokenExpiresAtUtc: '2026-12-11T12:00:00Z',
          user: { id: 'ua', email: 'a@bizflow.test', fullName: 'User A', isPlatformAdmin: false },
          activeOrganization: { id: 'org-a1', name: 'Account A Motors', slug: 'a-motors', role: 'Owner' },
          availableOrganizations: [
            { organizationId: 'org-a1', organizationName: 'Account A Motors', organizationSlug: 'a-motors', role: 'Owner' },
          ],
        },
        message: 'OK',
        errors: null,
      })
      .mockResolvedValueOnce({
        success: true,
        data: {
          requiresOrganizationSelection: false,
          accessToken: 'jwt-b',
          refreshToken: 'refresh-b',
          accessTokenExpiresAtUtc: '2026-12-04T12:00:00Z',
          refreshTokenExpiresAtUtc: '2026-12-11T12:00:00Z',
          user: { id: 'ub', email: 'b@bizflow.test', fullName: 'User B', isPlatformAdmin: false },
          activeOrganization: { id: 'org-b1', name: 'Account B Logistics', slug: 'b-logistics', role: 'Admin' },
          availableOrganizations: [
            { organizationId: 'org-b1', organizationName: 'Account B Logistics', organizationSlug: 'b-logistics', role: 'Admin' },
          ],
        },
        message: 'OK',
        errors: null,
      });

    vi.spyOn(authService, 'logout').mockResolvedValue({
      success: true,
      data: { isSuccess: true, message: 'Logged out' },
      message: 'OK',
      errors: null,
    });

    const Harness = () => {
      const { login, logout } = useAuth();
      return (
        <>
          <button onClick={() => void login({ email: 'a@bizflow.test', password: 'Password123!' })}>
            Login A
          </button>
          <button onClick={() => void logout()}>Logout</button>
          <button onClick={() => void login({ email: 'b@bizflow.test', password: 'Password123!' })}>
            Login B
          </button>
          <OrganizationsPage />
        </>
      );
    };

    renderWithProviders(<Harness />);

    await waitFor(() => {
      expect(organizationService.getUserOrganizations).toHaveBeenCalledTimes(1);
    });

    fireEvent.click(screen.getByRole('button', { name: 'Login A' }));
    await waitFor(() => {
      expect(screen.getByRole('heading', { name: 'Account A Motors' })).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole('button', { name: 'Logout' }));
    await waitFor(() => {
      expect(screen.queryByRole('heading', { name: 'Account A Motors' })).not.toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole('button', { name: 'Login B' }));
    await waitFor(() => {
      expect(screen.getByRole('heading', { name: 'Account B Logistics' })).toBeInTheDocument();
    });

    // Resolve the pre-logout Account A fetch now
    staleFetchDeferred.resolve({
      success: true,
      data: [
        { organizationId: 'org-a1', organizationName: 'Account A Motors', organizationSlug: 'a-motors', role: 'Owner' },
      ],
      message: 'OK',
      errors: null,
    });

    await waitFor(() => {
      expect(screen.getByRole('heading', { name: 'Account B Logistics' })).toBeInTheDocument();
    });
    expect(screen.queryByRole('heading', { name: 'Account A Motors' })).not.toBeInTheDocument();
  });

  it('5 & 6. Repeated logout/login cycles preserve monotonic versions and authoritative removal still works', async () => {
    vi.spyOn(organizationService, 'getUserOrganizations')
      .mockResolvedValueOnce({
        success: true,
        data: [
          { organizationId: 'org-1', organizationName: 'Org One', organizationSlug: 'org-1', role: 'Owner' },
        ],
        message: 'OK',
        errors: null,
      })
      .mockResolvedValueOnce({
        success: true,
        data: [
          { organizationId: 'org-2', organizationName: 'Org Two', organizationSlug: 'org-2', role: 'Owner' },
        ],
        message: 'OK',
        errors: null,
      });

    vi.spyOn(authService, 'login')
      .mockResolvedValueOnce({
        success: true,
        data: {
          requiresOrganizationSelection: false,
          accessToken: 'jwt-1',
          refreshToken: 'refresh-1',
          accessTokenExpiresAtUtc: '2026-12-04T12:00:00Z',
          refreshTokenExpiresAtUtc: '2026-12-11T12:00:00Z',
          user: { id: 'u1', email: 'u1@bizflow.test', fullName: 'User 1', isPlatformAdmin: false },
          activeOrganization: { id: 'org-1', name: 'Org One', slug: 'org-1', role: 'Owner' },
          availableOrganizations: [
            { organizationId: 'org-1', organizationName: 'Org One', organizationSlug: 'org-1', role: 'Owner' },
          ],
        },
        message: 'OK',
        errors: null,
      })
      .mockResolvedValueOnce({
        success: true,
        data: {
          requiresOrganizationSelection: false,
          accessToken: 'jwt-2',
          refreshToken: 'refresh-2',
          accessTokenExpiresAtUtc: '2026-12-04T12:00:00Z',
          refreshTokenExpiresAtUtc: '2026-12-11T12:00:00Z',
          user: { id: 'u2', email: 'u2@bizflow.test', fullName: 'User 2', isPlatformAdmin: false },
          activeOrganization: { id: 'org-2', name: 'Org Two', slug: 'org-2', role: 'Owner' },
          availableOrganizations: [
            { organizationId: 'org-2', organizationName: 'Org Two', organizationSlug: 'org-2', role: 'Owner' },
            { organizationId: 'org-3', organizationName: 'Org Three', organizationSlug: 'org-3', role: 'Member' },
          ],
        },
        message: 'OK',
        errors: null,
      });

    vi.spyOn(authService, 'logout').mockResolvedValue({
      success: true,
      data: { isSuccess: true, message: 'Logged out' },
      message: 'OK',
      errors: null,
    });

    const Harness = () => {
      const { login, logout, refreshAvailableOrganizations, organizationsVersion } = useAuth();
      return (
        <>
          <span data-testid="org-version">{organizationsVersion}</span>
          <button onClick={() => void login({ email: 'u1@bizflow.test', password: 'Password123!' })}>
            Cycle Login 1
          </button>
          <button onClick={() => void logout()}>Logout</button>
          <button onClick={() => void login({ email: 'u2@bizflow.test', password: 'Password123!' })}>
            Cycle Login 2
          </button>
          <button onClick={() => void refreshAvailableOrganizations()}>Remove Org Three</button>
          <OrganizationsPage />
        </>
      );
    };

    renderWithProviders(<Harness />);

    fireEvent.click(screen.getByRole('button', { name: 'Cycle Login 1' }));
    await waitFor(() => expect(screen.getByTestId('org-version')).toHaveTextContent('1'));

    fireEvent.click(screen.getByRole('button', { name: 'Logout' }));
    await waitFor(() => expect(screen.getByTestId('org-version')).toHaveTextContent('2'));

    fireEvent.click(screen.getByRole('button', { name: 'Cycle Login 2' }));
    await waitFor(() => {
      expect(screen.getByTestId('org-version')).toHaveTextContent('3');
      expect(screen.getByRole('heading', { name: 'Org Three' })).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole('button', { name: 'Remove Org Three' }));
    await waitFor(() => {
      expect(screen.getByTestId('org-version')).toHaveTextContent('4');
      expect(screen.queryByRole('heading', { name: 'Org Three' })).not.toBeInTheDocument();
    });
    expect(screen.getByRole('heading', { name: 'Org Two' })).toBeInTheDocument();
  });
});
