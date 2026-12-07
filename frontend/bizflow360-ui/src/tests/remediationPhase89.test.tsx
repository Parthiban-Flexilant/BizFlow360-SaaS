import React, { useState } from 'react';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { MemoryRouter, Routes, Route, useNavigate } from 'react-router-dom';
import { ThemeProvider } from '../context/ThemeContext';
import { ToastProvider } from '../context/ToastContext';
import { AuthProvider, useAuth } from '../context/AuthContext';
import { ProtectedRoute } from '../components/auth/ProtectedRoute';
import { AppLayout } from '../layout/AppLayout';
import { TopNavbar } from '../layout/TopNavbar';
import { NotificationDropdown } from '../layout/NotificationDropdown';
import { OrganizationsPage } from '../pages/OrganizationsPage';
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

describe('Phase 8.9 Frontend Functional Remediation', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
    tokenStorage.clearTokens();
    localStorage.clear();
    sessionStorage.clear();
  });

  it('1. Authenticated user without an active organization can open organization selection from ProtectedRoute fallback', async () => {
    vi.spyOn(authService, 'login').mockResolvedValueOnce({
      success: true,
      data: {
        requiresOrganizationSelection: true,
        accessToken: 'unscoped-jwt',
        refreshToken: 'unscoped-refresh',
        accessTokenExpiresAtUtc: '2026-12-03T18:00:00Z',
        refreshTokenExpiresAtUtc: '2026-12-10T18:00:00Z',
        user: { id: 'u1', email: 'multi@bizflow.test', fullName: 'Multi User', isPlatformAdmin: false },
        activeOrganization: null,
        availableOrganizations: [
          { organizationId: 'org-1', organizationName: 'Alpha Motors', organizationSlug: 'alpha-motors', role: 'Owner' },
          { organizationId: 'org-2', organizationName: 'Beta Logistics', organizationSlug: 'beta-logistics', role: 'Admin' },
        ],
      },
      message: 'Select org',
      errors: null,
    });

    const LoginTrigger = () => {
      const { login, closeOrgSelector } = useAuth();
      const navigate = useNavigate();
      return (
        <button
          onClick={async () => {
            await login({ email: 'multi@bizflow.test', password: 'Password123!' });
            closeOrgSelector();
            navigate('/');
          }}
        >
          Trigger Multi Login
        </button>
      );
    };

    renderWithProviders(
      <Routes>
        <Route path="/login" element={<LoginTrigger />} />
        <Route element={<ProtectedRoute />}>
          <Route path="/" element={<div>Protected Content</div>} />
        </Route>
      </Routes>
    );
    fireEvent.click(screen.getByRole('button', { name: /Trigger Multi Login/i }));

    await waitFor(() => {
      expect(screen.getByText('Organization Workspace Required')).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole('button', { name: /Select Active Organization/i }));

    await waitFor(() => {
      expect(screen.getAllByText('Choose Your Workspace')).toHaveLength(1);
      expect(screen.getByText('Alpha Motors')).toBeInTheDocument();
      expect(screen.getByText('Beta Logistics')).toBeInTheDocument();
    });
  });

  it('2. Authenticated user without organizations can open onboarding from ProtectedRoute fallback', async () => {
    vi.spyOn(authService, 'login').mockResolvedValueOnce({
      success: true,
      data: {
        requiresOrganizationSelection: false,
        accessToken: 'unscoped-0',
        refreshToken: 'refresh-0',
        accessTokenExpiresAtUtc: '2026-12-03T18:00:00Z',
        refreshTokenExpiresAtUtc: '2026-12-10T18:00:00Z',
        user: { id: 'u2', email: 'zero@bizflow.test', fullName: 'Zero User', isPlatformAdmin: false },
        activeOrganization: null,
        availableOrganizations: [],
      },
      message: 'No orgs',
      errors: null,
    });

    const LoginTrigger = () => {
      const { login, closeOrgOnboarding } = useAuth();
      const navigate = useNavigate();
      return (
        <button
          onClick={async () => {
            await login({ email: 'zero@bizflow.test', password: 'Password123!' });
            closeOrgOnboarding();
            navigate('/');
          }}
        >
          Trigger Zero Login
        </button>
      );
    };

    renderWithProviders(
      <Routes>
        <Route path="/login" element={<LoginTrigger />} />
        <Route element={<ProtectedRoute />}>
          <Route path="/" element={<div>Protected Content</div>} />
        </Route>
      </Routes>
    );
    fireEvent.click(screen.getByRole('button', { name: /Trigger Zero Login/i }));

    await waitFor(() => {
      expect(screen.getByText('Organization Workspace Required')).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole('button', { name: /Onboard Your Organization/i }));

    await waitFor(() => {
      expect(screen.getAllByText('Create Your Workspace')).toHaveLength(1);
      expect(screen.getByLabelText(/Organization Name/i)).toBeInTheDocument();
    });
  });

  it('3. Modals are not mounted twice inside ProtectedRoute + AppLayout', async () => {
    vi.spyOn(authService, 'login').mockResolvedValueOnce({
      success: true,
      data: {
        requiresOrganizationSelection: false,
        accessToken: 'scoped-jwt',
        refreshToken: 'scoped-refresh',
        accessTokenExpiresAtUtc: '2026-12-03T18:00:00Z',
        refreshTokenExpiresAtUtc: '2026-12-10T18:00:00Z',
        user: { id: 'u3', email: 'single@bizflow.test', fullName: 'Single User', isPlatformAdmin: false },
        activeOrganization: { id: 'org-1', name: 'Alpha Motors', slug: 'alpha-motors', role: 'Owner' },
        availableOrganizations: [
          { organizationId: 'org-1', organizationName: 'Alpha Motors', organizationSlug: 'alpha-motors', role: 'Owner' },
        ],
      },
      message: 'OK',
      errors: null,
    });

    const LoginTrigger = () => {
      const { login } = useAuth();
      const navigate = useNavigate();
      return (
        <button
          onClick={async () => {
            await login({ email: 'single@bizflow.test', password: 'Password123!' });
            navigate('/');
          }}
        >
          Sign In
        </button>
      );
    };

    const DashboardWithTrigger = () => {
      const { openOrgSelector } = useAuth();
      return (
        <div>
          <span>Dashboard Child</span>
          <button onClick={openOrgSelector}>Open Org Selector</button>
        </div>
      );
    };

    renderWithProviders(
      <Routes>
        <Route path="/login" element={<LoginTrigger />} />
        <Route element={<ProtectedRoute />}>
          <Route path="/" element={<AppLayout />}>
            <Route index element={<DashboardWithTrigger />} />
          </Route>
        </Route>
      </Routes>
    );
    fireEvent.click(screen.getByRole('button', { name: /Sign In/i }));

    await waitFor(() => {
      expect(screen.getByText('Dashboard Child')).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole('button', { name: /Open Org Selector/i }));

    await waitFor(() => {
      expect(screen.getAllByRole('dialog')).toHaveLength(1);
      expect(screen.getAllByText('Choose Your Workspace')).toHaveLength(1);
    });
  });

  it('4. TopNavbar no longer presents non-functional search input or Ctrl+K hint', () => {
    renderWithProviders(<TopNavbar onOpenMobileNav={vi.fn()} />);

    expect(screen.queryByRole('searchbox')).not.toBeInTheDocument();
    expect(screen.queryByPlaceholderText(/Search orders/i)).not.toBeInTheDocument();
    expect(screen.queryByText(/Ctrl\+K/i)).not.toBeInTheDocument();
  });

  it('5. NotificationDropdown shows an honest empty state without fictional alerts', () => {
    renderWithProviders(<NotificationDropdown />);

    const bellButton = screen.getByRole('button', { name: /View notifications/i });
    expect(screen.queryByText('3')).not.toBeInTheDocument();

    fireEvent.click(bellButton);

    expect(screen.getByText('No notifications')).toBeInTheDocument();
    expect(screen.queryByText(/Apex Auto/i)).not.toBeInTheDocument();
    expect(screen.queryByText(/MySQL 8\.4 LTS/i)).not.toBeInTheDocument();
  });

  it('6. In-session workspace switching does not unmount the protected page or lose local state', async () => {
    vi.spyOn(authService, 'login').mockResolvedValueOnce({
      success: true,
      data: {
        requiresOrganizationSelection: false,
        accessToken: 'alpha-jwt',
        refreshToken: 'alpha-refresh',
        accessTokenExpiresAtUtc: '2026-12-03T18:00:00Z',
        refreshTokenExpiresAtUtc: '2026-12-10T18:00:00Z',
        user: { id: 'u6', email: 'switch@bizflow.test', fullName: 'Switch User', isPlatformAdmin: false },
        activeOrganization: { id: 'org-a', name: 'Alpha Motors', slug: 'alpha-motors', role: 'Owner' },
        availableOrganizations: [
          { organizationId: 'org-a', organizationName: 'Alpha Motors', organizationSlug: 'alpha-motors', role: 'Owner' },
          { organizationId: 'org-b', organizationName: 'Beta Logistics', organizationSlug: 'beta-logistics', role: 'Admin' },
        ],
      },
      message: 'OK',
      errors: null,
    });

    let resolveSwitch!: (val: Awaited<ReturnType<typeof authService.selectOrganization>>) => void;
    const selectSpy = vi.spyOn(authService, 'selectOrganization').mockImplementationOnce(
      () =>
        new Promise((resolve) => {
          resolveSwitch = resolve;
        })
    );

    const StatefulProtectedPage = () => {
      const [localNote, setLocalNote] = useState('');
      const { selectOrganization, activeOrganization } = useAuth();
      return (
        <div>
          <span data-testid="org-name">{activeOrganization?.name}</span>
          <input
            aria-label="Unsaved local note"
            value={localNote}
            onChange={(e) => setLocalNote(e.target.value)}
          />
          <button onClick={() => selectOrganization('org-b')}>Switch Now</button>
        </div>
      );
    };

    const LoginTrigger = () => {
      const { login } = useAuth();
      const navigate = useNavigate();
      return (
        <button
          onClick={async () => {
            await login({ email: 'switch@bizflow.test', password: 'Password123!' });
            navigate('/');
          }}
        >
          Sign In
        </button>
      );
    };

    renderWithProviders(
      <Routes>
        <Route path="/login" element={<LoginTrigger />} />
        <Route element={<ProtectedRoute />}>
          <Route path="/" element={<StatefulProtectedPage />} />
        </Route>
      </Routes>
    );
    fireEvent.click(screen.getByRole('button', { name: /Sign In/i }));

    await waitFor(() => {
      expect(screen.getByTestId('org-name')).toHaveTextContent('Alpha Motors');
    });

    const input = screen.getByLabelText(/Unsaved local note/i) as HTMLInputElement;
    fireEvent.change(input, { target: { value: 'Draft work in progress' } });

    fireEvent.click(screen.getByRole('button', { name: /Switch Now/i }));

    await waitFor(() => {
      expect(selectSpy).toHaveBeenCalledTimes(1);
    });

    // Protected page must remain mounted with local state intact while switch is in flight
    expect(screen.queryByRole('status', { name: /Loading session/i })).not.toBeInTheDocument();
    expect(screen.getByLabelText(/Unsaved local note/i)).toHaveValue('Draft work in progress');

    resolveSwitch({
      success: true,
      data: {
        accessToken: 'beta-jwt',
        refreshToken: 'beta-refresh',
        accessTokenExpiresAtUtc: '2026-12-03T18:00:00Z',
        refreshTokenExpiresAtUtc: '2026-12-10T18:00:00Z',
        user: { id: 'u6', email: 'switch@bizflow.test', fullName: 'Switch User', isPlatformAdmin: false },
        selectedOrganization: { id: 'org-b', name: 'Beta Logistics', slug: 'beta-logistics', role: 'Admin' },
      },
      message: 'Switched',
      errors: null,
    });

    await waitFor(() => {
      expect(screen.getByTestId('org-name')).toHaveTextContent('Beta Logistics');
    });
    expect(screen.getByLabelText(/Unsaved local note/i)).toHaveValue('Draft work in progress');
  });

  it('7. Initial authentication loading still shows the loading screen in ProtectedRoute', async () => {
    let resolveLogin!: (val: Awaited<ReturnType<typeof authService.login>>) => void;
    vi.spyOn(authService, 'login').mockImplementationOnce(
      () =>
        new Promise((resolve) => {
          resolveLogin = resolve;
        })
    );

    const LoginTrigger = () => {
      const { login } = useAuth();
      const navigate = useNavigate();
      return (
        <button
          onClick={() => {
            void login({ email: 'init@bizflow.test', password: 'Password123!' });
            navigate('/');
          }}
        >
          Start Initial Auth
        </button>
      );
    };

    renderWithProviders(
      <Routes>
        <Route path="/login" element={<LoginTrigger />} />
        <Route element={<ProtectedRoute />}>
          <Route path="/" element={<div>Protected Ready</div>} />
        </Route>
      </Routes>,
      ['/login']
    );
    fireEvent.click(screen.getByRole('button', { name: /Start Initial Auth/i }));

    await waitFor(() => {
      expect(screen.getByRole('status', { name: /Loading session/i })).toBeInTheDocument();
    });

    resolveLogin({
      success: true,
      data: {
        requiresOrganizationSelection: false,
        accessToken: 'jwt-init',
        refreshToken: 'refresh-init',
        accessTokenExpiresAtUtc: '2026-12-03T18:00:00Z',
        refreshTokenExpiresAtUtc: '2026-12-10T18:00:00Z',
        user: { id: 'u7', email: 'init@bizflow.test', fullName: 'Init User', isPlatformAdmin: false },
        activeOrganization: { id: 'org-1', name: 'Alpha Motors', slug: 'alpha-motors', role: 'Owner' },
        availableOrganizations: [
          { organizationId: 'org-1', organizationName: 'Alpha Motors', organizationSlug: 'alpha-motors', role: 'Owner' },
        ],
      },
      message: 'OK',
      errors: null,
    });

    await waitFor(() => {
      expect(screen.getByText('Protected Ready')).toBeInTheDocument();
    });
  });

  it('8. OrganizationsPage updates when availableOrganizations changes from one non-empty list to another without duplicates', async () => {
    vi.spyOn(organizationService, 'getUserOrganizations')
      .mockResolvedValueOnce({
        success: true,
        data: [
          { organizationId: 'org-1', organizationName: 'Alpha Motors', organizationSlug: 'alpha-motors', role: 'Owner' },
        ],
        message: 'OK',
        errors: null,
      })
      .mockResolvedValueOnce({
        success: true,
        data: [
          { organizationId: 'org-1', organizationName: 'Alpha Motors', organizationSlug: 'alpha-motors', role: 'Owner' },
          { organizationId: 'org-2', organizationName: 'Gamma Fleet', organizationSlug: 'gamma-fleet', role: 'Owner' },
        ],
        message: 'OK',
        errors: null,
      });

    vi.spyOn(authService, 'login').mockResolvedValueOnce({
      success: true,
      data: {
        requiresOrganizationSelection: false,
        accessToken: 'jwt-1',
        refreshToken: 'refresh-1',
        accessTokenExpiresAtUtc: '2026-12-03T18:00:00Z',
        refreshTokenExpiresAtUtc: '2026-12-10T18:00:00Z',
        user: { id: 'u8', email: 'orgs@bizflow.test', fullName: 'Org User', isPlatformAdmin: false },
        activeOrganization: { id: 'org-1', name: 'Alpha Motors', slug: 'alpha-motors', role: 'Owner' },
        availableOrganizations: [
          { organizationId: 'org-1', organizationName: 'Alpha Motors', organizationSlug: 'alpha-motors', role: 'Owner' },
        ],
      },
      message: 'OK',
      errors: null,
    });

    const Harness = () => {
      const { login, refreshAvailableOrganizations } = useAuth();
      return (
        <>
          <button onClick={() => login({ email: 'orgs@bizflow.test', password: 'Password123!' })}>
            Sign In
          </button>
          <button onClick={() => refreshAvailableOrganizations()}>Sync New Org</button>
          <OrganizationsPage />
        </>
      );
    };

    renderWithProviders(<Harness />);
    fireEvent.click(screen.getByRole('button', { name: /Sign In/i }));

    await waitFor(() => {
      expect(screen.getAllByText('Alpha Motors')).toHaveLength(1);
    });

    fireEvent.click(screen.getByRole('button', { name: /Sync New Org/i }));

    await waitFor(() => {
      expect(screen.getByText('Gamma Fleet')).toBeInTheDocument();
    });
    expect(screen.getAllByText('Alpha Motors')).toHaveLength(1);
  });
});
